using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using identity_service.Models;
using Microsoft.Data.SqlClient;

namespace identity_service.Services;

public class IdentityRepository
{
    private readonly DatabaseOptions _options;
    private readonly JwtTokenService _jwtTokenService;

    public IdentityRepository(DatabaseOptions options, JwtTokenService jwtTokenService)
    {
        _options = options;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<IReadOnlyList<AuthUserDto>> GetUsersAsync(CancellationToken cancellationToken, string? roleCode = null, bool? active = null)
    {
        var sql = new StringBuilder(UserSelectSql).AppendLine(" WHERE 1 = 1");
        var parameters = new List<DbParameter>();

        if (!string.IsNullOrWhiteSpace(roleCode))
        {
            sql.AppendLine(" AND r.ma_vai_tro = @roleCode");
            parameters.Add(CreateParameter("@roleCode", roleCode.Trim().ToUpperInvariant()));
        }

        if (active.HasValue)
        {
            sql.AppendLine(" AND u.dang_hoat_dong = @active");
            parameters.Add(CreateParameter("@active", active.Value));
        }

        sql.AppendLine(" ORDER BY u.ngay_tao DESC;");
        return await QueryAsync(sql.ToString(), ReadUser, cancellationToken, parameters);
    }

    public async Task<AuthUserDto?> GetUserByIdAsync(long id, CancellationToken cancellationToken)
    {
        var users = await QueryAsync(
            UserSelectSql + " WHERE u.id_nguoi_dung = @id;",
            ReadUser,
            cancellationToken,
            new[] { CreateParameter("@id", id) });
        return users.FirstOrDefault();
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Username, "username");
        ValidateRequired(request.Email, "email");
        ValidateRequired(request.Password, "password");
        ValidateRequired(request.DisplayName, "displayName");

        var roleCode = string.IsNullOrWhiteSpace(request.RoleCode) ? "GUEST" : request.RoleCode.Trim().ToUpperInvariant();
        var username = request.Username.Trim();
        var email = NormalizeEmail(request.Email);
        var (hash, salt) = HashPassword(request.Password);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        if (await UsernameExistsAsync(connection, username, cancellationToken))
        {
            throw new ArgumentException("username already exists");
        }

        if (await EmailExistsAsync(connection, email, cancellationToken))
        {
            throw new ArgumentException("email already exists");
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @roleId INT = (SELECT TOP 1 id_vai_tro FROM dbo.vai_tro WHERE ma_vai_tro = @roleCode);
            IF @roleId IS NULL
                THROW 50001, 'Role not found.', 1;

            INSERT INTO dbo.nguoi_dung (
                ten_dang_nhap,
                ho_ten,
                dia_chi_email,
                so_dien_thoai,
                mat_khau_hash,
                mat_khau_salt,
                id_don_vi_tu_content,
                id_vai_tro
            )
            OUTPUT INSERTED.id_nguoi_dung
            VALUES (
                @username,
                @displayName,
                @email,
                @phone,
                @passwordHash,
                @passwordSalt,
                @unitId,
                @roleId
            );
            """;
        AddParameter(command, "@username", username);
        AddParameter(command, "@displayName", request.DisplayName.Trim());
        AddParameter(command, "@email", email);
        AddParameter(command, "@phone", TrimToNull(request.Phone));
        AddParameter(command, "@passwordHash", hash);
        AddParameter(command, "@passwordSalt", salt);
        AddParameter(command, "@unitId", request.UnitIdFromContent);
        AddParameter(command, "@roleCode", roleCode);

        var id = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        var user = await GetUserByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Created user could not be loaded.");

        return CreateAuthResponse(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.UsernameOrEmail, "usernameOrEmail");
        ValidateRequired(request.Password, "password");

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                u.id_nguoi_dung,
                u.mat_khau_hash,
                u.mat_khau_salt
            FROM dbo.nguoi_dung u
            WHERE u.dang_hoat_dong = 1
              AND (u.ten_dang_nhap = @login OR u.dia_chi_email = @login);
            """;
        AddParameter(command, "@login", request.UsernameOrEmail.Trim());

        long userId;
        string? storedHash;
        string? salt;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            userId = reader.GetInt64(0);
            storedHash = GetNullableString(reader, 1);
            salt = GetNullableString(reader, 2);
        }

        if (string.IsNullOrWhiteSpace(storedHash) || string.IsNullOrWhiteSpace(salt) ||
            !VerifyPassword(request.Password, salt, storedHash))
        {
            return null;
        }

        await UpdateLastLoginAsync(connection, userId, cancellationToken);

        var user = await GetUserByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Authenticated user could not be loaded.");
        return CreateAuthResponse(user);
    }

    public async Task<AuthResponse> LoginWithSsoAsync(SsoLoginRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Email, "email");

        var email = NormalizeEmail(request.Email);
        if (!IsSupportedTdmuEmail(email))
        {
            throw new ArgumentException("Only @student.tdmu.edu.vn or @tdmu.edu.vn emails are supported for SSO.");
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        var existingUser = await GetUserByLoginAsync(connection, email, cancellationToken);
        if (existingUser != null)
        {
            await UpdateLastLoginAsync(connection, existingUser.Id, cancellationToken);
            var refreshedUser = await GetUserByIdAsync(existingUser.Id, cancellationToken)
                ?? throw new InvalidOperationException("Authenticated SSO user could not be loaded.");
            return CreateAuthResponse(refreshedUser);
        }

        var roleCode = ResolveSsoRoleCode(email, request.RoleCode);
        var roleId = await ResolveRoleIdAsync(connection, roleCode, cancellationToken);
        var username = await GenerateAvailableUsernameAsync(connection, email, cancellationToken);
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? BuildDisplayNameFromEmail(email)
            : request.DisplayName.Trim();
        var (hash, salt) = HashPassword(Guid.NewGuid().ToString("N"));

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.nguoi_dung (
                ten_dang_nhap,
                id_sso_ben_ngoai,
                ho_ten,
                dia_chi_email,
                mat_khau_hash,
                mat_khau_salt,
                id_vai_tro
            )
            OUTPUT INSERTED.id_nguoi_dung
            VALUES (
                @username,
                @externalId,
                @displayName,
                @email,
                @passwordHash,
                @passwordSalt,
                @roleId
            );
            """;
        AddParameter(command, "@username", username);
        AddParameter(command, "@externalId", TrimToNull(request.ExternalId) ?? $"sso:{email}");
        AddParameter(command, "@displayName", displayName);
        AddParameter(command, "@email", email);
        AddParameter(command, "@passwordHash", hash);
        AddParameter(command, "@passwordSalt", salt);
        AddParameter(command, "@roleId", roleId);

        var userId = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        var user = await GetUserByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Created SSO user could not be loaded.");
        return CreateAuthResponse(user);
    }

    public async Task<string?> CreatePasswordResetTokenAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.UsernameOrEmail, "usernameOrEmail");
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.nguoi_dung
            SET token_dat_lai_mat_khau = @token,
                token_dat_lai_het_han = DATEADD(minute, 30, SYSUTCDATETIME()),
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE dang_hoat_dong = 1
              AND (ten_dang_nhap = @login OR dia_chi_email = @login);
            """;
        AddParameter(command, "@token", token);
        AddParameter(command, "@login", request.UsernameOrEmail.Trim());
        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        return affected == 0 ? null : token;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Token, "token");
        ValidateRequired(request.NewPassword, "newPassword");
        var (hash, salt) = HashPassword(request.NewPassword);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.nguoi_dung
            SET mat_khau_hash = @passwordHash,
                mat_khau_salt = @passwordSalt,
                token_dat_lai_mat_khau = NULL,
                token_dat_lai_het_han = NULL,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE token_dat_lai_mat_khau = @token
              AND token_dat_lai_het_han >= SYSUTCDATETIME();
            """;
        AddParameter(command, "@passwordHash", hash);
        AddParameter(command, "@passwordSalt", salt);
        AddParameter(command, "@token", request.Token.Trim());
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<AuthUserDto?> UpdateUserRoleAsync(long userId, UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.RoleCode, "roleCode");
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @roleId INT = (SELECT TOP 1 id_vai_tro FROM dbo.vai_tro WHERE ma_vai_tro = @roleCode);
            IF @roleId IS NULL
                THROW 50001, 'Role not found.', 1;

            UPDATE dbo.nguoi_dung
            SET id_vai_tro = @roleId,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_nguoi_dung = @userId;
            """;
        AddParameter(command, "@roleCode", request.RoleCode.Trim().ToUpperInvariant());
        AddParameter(command, "@userId", userId);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        return affected == 0 ? null : await GetUserByIdAsync(userId, cancellationToken);
    }

    public async Task<AuthUserDto?> AdminAssignUserRoleAsync(long userId, AdminAssignUserRoleRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RoleCode))
        {
            return await UpdateUserRoleAsync(userId, new UpdateUserRoleRequest(request.RoleCode), cancellationToken);
        }

        if (!request.RoleId.HasValue)
        {
            throw new ArgumentException("roleId or roleCode is required");
        }

        var roleCode = await GetRoleCodeByIdAsync(request.RoleId.Value, cancellationToken)
            ?? throw new ArgumentException("Role not found.");

        return await UpdateUserRoleAsync(userId, new UpdateUserRoleRequest(roleCode), cancellationToken);
    }

    public async Task<AuthUserDto?> UpdateUserStatusAsync(long userId, AdminUpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Status, "status");
        var normalized = request.Status.Trim().ToLowerInvariant();
        bool active = normalized switch
        {
            "active" => true,
            "unlock" => true,
            "locked" => false,
            "inactive" => false,
            _ => throw new ArgumentException("status must be active, unlock, locked or inactive")
        };

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.nguoi_dung
            SET dang_hoat_dong = @active,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_nguoi_dung = @userId;
            """;
        AddParameter(command, "@active", active);
        AddParameter(command, "@userId", userId);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        return affected == 0 ? null : await GetUserByIdAsync(userId, cancellationToken);
    }

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken)
    {
        const string sql = "SELECT id_vai_tro, ma_vai_tro, ten_vai_tro, mo_ta FROM dbo.vai_tro ORDER BY id_vai_tro;";
        return QueryAsync(sql, reader => new RoleDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), GetNullableString(reader, 3)), cancellationToken);
    }

    public async Task<RoleDto> CreateRoleAsync(AdminCreateRoleRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Name, "name");

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? ToCode(request.Name)
            : request.Code.Trim().ToUpperInvariant();

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var duplicateCommand = connection.CreateCommand();
        duplicateCommand.CommandText = "SELECT COUNT(1) FROM dbo.vai_tro WHERE ma_vai_tro = @code;";
        AddParameter(duplicateCommand, "@code", code);
        var exists = Convert.ToInt32(await duplicateCommand.ExecuteScalarAsync(cancellationToken)) > 0;
        if (exists)
        {
            throw new ArgumentException("role code already exists");
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.vai_tro (ma_vai_tro, ten_vai_tro, mo_ta, la_vai_tro_he_thong)
            OUTPUT INSERTED.id_vai_tro
            VALUES (@code, @name, @description, @isSystemRole);
            """;
        AddParameter(command, "@code", code);
        AddParameter(command, "@name", request.Name.Trim());
        AddParameter(command, "@description", TrimToNull(request.Description));
        AddParameter(command, "@isSystemRole", request.IsSystemRole);

        var id = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        return new RoleDto(id, code, request.Name.Trim(), TrimToNull(request.Description));
    }

    public Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken)
    {
        const string sql = "SELECT id_quyen_han, ma_quyen_han, ten_quyen_han, ma_phan_he, mo_ta FROM dbo.quyen_han ORDER BY ma_phan_he, ma_quyen_han;";
        return QueryAsync(sql, ReadPermission, cancellationToken);
    }

    public async Task<IReadOnlyList<RolePermissionsDto>> GetRolePermissionsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                r.id_vai_tro, r.ma_vai_tro, r.ten_vai_tro, r.mo_ta,
                p.id_quyen_han, p.ma_quyen_han, p.ten_quyen_han, p.ma_phan_he, p.mo_ta
            FROM dbo.vai_tro r
            LEFT JOIN dbo.vai_tro_quyen_han rp ON rp.id_vai_tro = r.id_vai_tro
            LEFT JOIN dbo.quyen_han p ON p.id_quyen_han = rp.id_quyen_han
            ORDER BY r.id_vai_tro, p.ma_phan_he, p.ma_quyen_han;
            """;

        var rows = await QueryAsync(sql, reader =>
        {
            var role = new RoleDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), GetNullableString(reader, 3));
            PermissionDto? permission = reader.IsDBNull(4)
                ? null
                : new PermissionDto(reader.GetInt32(4), reader.GetString(5), reader.GetString(6), reader.GetString(7), GetNullableString(reader, 8));
            return (role, permission);
        }, cancellationToken);

        return rows
            .GroupBy(row => row.role.Id)
            .Select(group => new RolePermissionsDto(
                group.First().role,
                group.Where(row => row.permission != null).Select(row => row.permission!).ToList()))
            .ToList();
    }

    public async Task<RolePermissionAssignmentDto> AssignPermissionToRoleAsync(int roleId, AdminAssignPermissionRequest request, CancellationToken cancellationToken)
    {
        int? permissionId = null;
        if (!string.IsNullOrWhiteSpace(request.PermissionId) && int.TryParse(request.PermissionId, out var parsedPermissionId))
        {
            permissionId = parsedPermissionId;
        }

        permissionId ??= await ResolvePermissionIdByCodeAsync(request.PermissionCode ?? request.PermissionId, cancellationToken);
        if (permissionId == null)
        {
            throw new ArgumentException("permissionId or permissionCode is required");
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            IF NOT EXISTS (
                SELECT 1 FROM dbo.vai_tro_quyen_han WHERE id_vai_tro = @roleId AND id_quyen_han = @permissionId
            )
            BEGIN
                INSERT INTO dbo.vai_tro_quyen_han (id_vai_tro, id_quyen_han)
                VALUES (@roleId, @permissionId);
            END;
            """;
        AddParameter(command, "@roleId", roleId);
        AddParameter(command, "@permissionId", permissionId.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);

        return new RolePermissionAssignmentDto(roleId, permissionId.Value, DateTime.UtcNow);
    }

    public async Task<bool> RemovePermissionFromRoleAsync(int roleId, string permissionRef, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(permissionRef))
        {
            return false;
        }

        int? permissionId = int.TryParse(permissionRef, out var parsed)
            ? parsed
            : await ResolvePermissionIdByCodeAsync(permissionRef, cancellationToken);

        if (!permissionId.HasValue)
        {
            return false;
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.vai_tro_quyen_han WHERE id_vai_tro = @roleId AND id_quyen_han = @permissionId;";
        AddParameter(command, "@roleId", roleId);
        AddParameter(command, "@permissionId", permissionId.Value);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetAuditLogsAsync(long? userId, int days, CancellationToken cancellationToken)
    {
        var sql = new StringBuilder("""
            SELECT id_nhat_ky, id_nguoi_dung, hanh_dong, chi_tiet, dia_chi_ip, user_agent, ngay_tao
            FROM dbo.nhat_ky_he_thong_auth
            WHERE ngay_tao >= DATEADD(day, -@days, SYSUTCDATETIME())
            """);
        var parameters = new List<DbParameter> { CreateParameter("@days", days) };

        if (userId.HasValue)
        {
            sql.AppendLine(" AND id_nguoi_dung = @userId");
            parameters.Add(CreateParameter("@userId", userId.Value));
        }

        sql.AppendLine(" ORDER BY ngay_tao DESC, id_nhat_ky DESC;");
        return await QueryAsync(sql.ToString(), reader => new AuditLogDto(
            reader.GetInt64(0),
            GetNullableInt64(reader, 1),
            reader.GetString(2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            GetNullableString(reader, 5),
            reader.GetDateTime(6)), cancellationToken, parameters);
    }

    public async Task WriteAuditLogAsync(long? userId, string action, string? detail, string? ipAddress, string? userAgent, CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.nhat_ky_he_thong_auth (id_nguoi_dung, hanh_dong, chi_tiet, dia_chi_ip, user_agent)
            VALUES (@userId, @action, @detail, @ipAddress, @userAgent);
            """;
        AddParameter(command, "@userId", userId);
        AddParameter(command, "@action", action.Trim().ToUpperInvariant());
        AddParameter(command, "@detail", TrimToNull(detail));
        AddParameter(command, "@ipAddress", TrimToNull(ipAddress));
        AddParameter(command, "@userAgent", TrimToNull(userAgent));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return false;
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.token_thu_hoi WHERE jti = @jti AND ngay_het_han >= SYSUTCDATETIME();";
        AddParameter(command, "@jti", jti.Trim());
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    public async Task RevokeTokenAsync(string jti, long? userId, DateTime expiresAtUtc, string? reason, string? ipAddress, string? userAgent, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            throw new ArgumentException("jti is required");
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.token_thu_hoi WHERE jti = @jti)
            BEGIN
                INSERT INTO dbo.token_thu_hoi (jti, id_nguoi_dung, ly_do, ngay_het_han)
                VALUES (@jti, @userId, @reason, @expiresAtUtc);
            END;
            """;
        AddParameter(command, "@jti", jti.Trim());
        AddParameter(command, "@userId", userId);
        AddParameter(command, "@reason", TrimToNull(reason));
        AddParameter(command, "@expiresAtUtc", expiresAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await WriteAuditLogAsync(userId, "TOKEN_REVOKED", reason ?? "Token revoked.", ipAddress, userAgent, cancellationToken);
    }

    private AuthResponse CreateAuthResponse(AuthUserDto user)
    {
        var token = _jwtTokenService.CreateToken(user);
        return new AuthResponse(token.Token, user, token.ExpiresAtUtc);
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        Func<DbDataReader, T> map,
        CancellationToken cancellationToken,
        IEnumerable<DbParameter>? parameters = null)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameters != null)
        {
            foreach (var parameter in parameters)
            {
                command.Parameters.Add(parameter);
            }
        }

        var items = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(map(reader));
        }

        return items;
    }

    private async Task<AuthUserDto?> GetUserByLoginAsync(DbConnection connection, string login, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = UserSelectSql + """
             WHERE u.dang_hoat_dong = 1
               AND (u.ten_dang_nhap = @login OR u.dia_chi_email = @login);
            """;
        AddParameter(command, "@login", login);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadUser(reader) : null;
    }

    private static async Task UpdateLastLoginAsync(DbConnection connection, long userId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE dbo.nguoi_dung SET lan_dang_nhap_cuoi = SYSUTCDATETIME(), ngay_cap_nhat = SYSUTCDATETIME() WHERE id_nguoi_dung = @id;";
        AddParameter(command, "@id", userId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<int> ResolveRoleIdAsync(DbConnection connection, string roleCode, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TOP 1 id_vai_tro FROM dbo.vai_tro WHERE ma_vai_tro = @roleCode;";
        AddParameter(command, "@roleCode", roleCode);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        if (value == null || value == DBNull.Value)
        {
            throw new ArgumentException($"Role not found for code: {roleCode}");
        }

        return Convert.ToInt32(value);
    }

    private async Task<string?> GetRoleCodeByIdAsync(long roleId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TOP 1 ma_vai_tro FROM dbo.vai_tro WHERE id_vai_tro = @roleId;";
        AddParameter(command, "@roleId", roleId);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value == null || value == DBNull.Value ? null : Convert.ToString(value);
    }

    private async Task<int?> ResolvePermissionIdByCodeAsync(string? permissionCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
        {
            return null;
        }

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TOP 1 id_quyen_han FROM dbo.quyen_han WHERE ma_quyen_han = @permissionCode;";
        AddParameter(command, "@permissionCode", permissionCode.Trim().ToUpperInvariant());
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value == null || value == DBNull.Value ? null : Convert.ToInt32(value);
    }

    private static async Task<string> GenerateAvailableUsernameAsync(DbConnection connection, string email, CancellationToken cancellationToken)
    {
        var baseUsername = email.Split('@')[0]
            .Trim()
            .ToLowerInvariant()
            .Replace(".", "-");

        if (string.IsNullOrWhiteSpace(baseUsername))
        {
            baseUsername = "tdmu-user";
        }

        for (var suffix = 0; suffix < 1000; suffix += 1)
        {
            var candidate = suffix == 0 ? baseUsername : $"{baseUsername}{suffix}";
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(1) FROM dbo.nguoi_dung WHERE ten_dang_nhap = @username;";
            AddParameter(command, "@username", candidate);
            var count = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
            if (count == 0)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Could not generate a unique username for SSO account.");
    }

    private static async Task<bool> UsernameExistsAsync(DbConnection connection, string username, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.nguoi_dung WHERE ten_dang_nhap = @username;";
        AddParameter(command, "@username", username);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    private static async Task<bool> EmailExistsAsync(DbConnection connection, string email, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.nguoi_dung WHERE dia_chi_email = @email;";
        AddParameter(command, "@email", email);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
    }

    private async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Identity database is disabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Identity database connection string is missing.");
        }

        if (!string.Equals(_options.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("identity-service currently supports sqlserver provider.");
        }

        var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private const string UserSelectSql = """
        SELECT
            u.id_nguoi_dung,
            u.ten_dang_nhap,
            u.id_sso_ben_ngoai,
            u.dia_chi_email,
            u.so_dien_thoai,
            COALESCE(u.ho_ten, u.ten_dang_nhap, u.dia_chi_email, CONVERT(NVARCHAR(30), u.id_nguoi_dung)),
            r.ma_vai_tro,
            r.ten_vai_tro,
            u.id_don_vi_tu_content,
            u.dang_hoat_dong,
            u.ngay_tao,
            u.lan_dang_nhap_cuoi
        FROM dbo.nguoi_dung u
        INNER JOIN dbo.vai_tro r ON r.id_vai_tro = u.id_vai_tro
        """;

    private static AuthUserDto ReadUser(DbDataReader reader)
    {
        return new AuthUserDto(
            reader.GetInt64(0),
            GetNullableString(reader, 1),
            GetNullableString(reader, 2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            reader.GetString(5),
            reader.GetString(6),
            reader.GetString(7),
            GetNullableInt64(reader, 8),
            reader.GetBoolean(9),
            reader.GetDateTime(10),
            GetNullableDateTime(reader, 11));
    }

    private static PermissionDto ReadPermission(DbDataReader reader)
    {
        return new PermissionDto(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            GetNullableString(reader, 4));
    }

    private static (string Hash, string Salt) HashPassword(string password)
    {
        var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (ComputeHash(password, salt), salt);
    }

    private static bool VerifyPassword(string password, string salt, string hash)
    {
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(ComputeHash(password, salt)),
            Encoding.UTF8.GetBytes(hash));
    }

    private static string ComputeHash(string password, string salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(password, Convert.FromBase64String(salt), 100_000, HashAlgorithmName.SHA256);
        return Convert.ToBase64String(pbkdf2.GetBytes(32));
    }

    private static DbParameter CreateParameter(string name, object? value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        command.Parameters.Add(CreateParameter(name, value));
    }

    private static void ValidateRequired(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{fieldName} is required.");
        }
    }

    private static bool IsSupportedTdmuEmail(string email)
    {
        return email.EndsWith("@student.tdmu.edu.vn", StringComparison.OrdinalIgnoreCase)
            || email.EndsWith("@tdmu.edu.vn", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeEmail(string value)
    {
        return value.Trim().ToLowerInvariant();
    }

    private static string ResolveSsoRoleCode(string email, string? requestedRoleCode)
    {
        if (!string.IsNullOrWhiteSpace(requestedRoleCode))
        {
            return requestedRoleCode.Trim().ToUpperInvariant();
        }

        return email.EndsWith("@student.tdmu.edu.vn", StringComparison.OrdinalIgnoreCase) ? "STUDENT" : "STAFF";
    }

    private static string BuildDisplayNameFromEmail(string email)
    {
        var localPart = email.Split('@')[0].Replace('.', ' ').Replace('-', ' ');
        var words = localPart.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return email;
        }

        return string.Join(" ", words.Select(static word => char.ToUpperInvariant(word[0]) + word[1..]));
    }

    private static string ToCode(string value)
    {
        var chars = value.Trim().ToUpperInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : "_"[0]).ToArray();
        var code = new string(chars);
        while (code.Contains("__", StringComparison.Ordinal))
        {
            code = code.Replace("__", "_", StringComparison.Ordinal);
        }

        return code.Trim('_');
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? GetNullableString(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static long? GetNullableInt64(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
    }

    private static DateTime? GetNullableDateTime(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    }
}
