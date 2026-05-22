using System.Data.Common;
using Microsoft.Data.SqlClient;
using support_service.Models;

namespace support_service.Services;

public partial class SupportRepository
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "NEW", "OPEN", "IN_PROGRESS", "RESOLVED", "CLOSED", "CANCELLED"
    };

    private static readonly HashSet<string> AllowedPriorities = new(StringComparer.OrdinalIgnoreCase)
    {
        "LOW", "MEDIUM", "HIGH", "URGENT"
    };

    private static readonly HashSet<string> AllowedRoleScopes = new(StringComparer.OrdinalIgnoreCase)
    {
        "GUEST", "STUDENT", "STAFF", "ADMIN"
    };

    private readonly DatabaseOptions _options;

    public SupportRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1;";
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(value) == 1;
    }

    public Task<IReadOnlyList<SupportCategoryDto>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_muc_ho_tro, ten_danh_muc, mo_ta, id_don_vi_xu_ly_tu_content, muc_uu_tien_mac_dinh, dang_hoat_dong
            FROM dbo.danh_muc_ho_tro
            WHERE 1 = 1
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += " ORDER BY ten_danh_muc;";
        return QueryAsync(sql, ReadCategory, cancellationToken);
    }

    public Task<IReadOnlyList<SupportTicketDto>> GetTicketsAsync(
        string? status,
        string? priority,
        long? requesterId,
        string? requesterEmail,
        long? assignedUserId,
        long? categoryId,
        string? query,
        CancellationToken cancellationToken)
    {
        var sql = TicketSelectSql + """
            WHERE 1 = 1
            """;

        var parameters = new List<DbParameter>();
        if (!string.IsNullOrWhiteSpace(status))
        {
            sql += " AND t.trang_thai_hien_tai = @status";
            parameters.Add(CreateParameter("@status", NormalizeStatus(status)));
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            sql += " AND t.muc_uu_tien = @priority";
            parameters.Add(CreateParameter("@priority", NormalizePriority(priority)));
        }

        if (requesterId.HasValue)
        {
            sql += " AND t.id_nguoi_gui_yeu_cau_tu_auth = @requesterId";
            parameters.Add(CreateParameter("@requesterId", requesterId.Value));
        }

        if (!string.IsNullOrWhiteSpace(requesterEmail))
        {
            sql += " AND t.email_nguoi_gui = @requesterEmail";
            parameters.Add(CreateParameter("@requesterEmail", NormalizeEmailOrNull(requesterEmail)));
        }

        if (assignedUserId.HasValue)
        {
            sql += " AND t.id_nguoi_duoc_phan_cong_tu_auth = @assignedUserId";
            parameters.Add(CreateParameter("@assignedUserId", assignedUserId.Value));
        }

        if (categoryId.HasValue)
        {
            sql += " AND t.id_danh_muc_ho_tro = @categoryId";
            parameters.Add(CreateParameter("@categoryId", categoryId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (t.ma_phieu_ho_tro LIKE @query OR t.chu_de LIKE @query OR t.mo_ta LIKE @query OR t.dia_diem_lien_quan LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        sql += " ORDER BY t.ngay_tao DESC, t.id_phieu_ho_tro DESC;";
        return QueryAsync(sql, ReadTicket, cancellationToken, parameters);
    }

    public async Task<SupportTicketDto?> GetTicketByIdAsync(long id, CancellationToken cancellationToken)
    {
        var sql = TicketSelectSql + " WHERE t.id_phieu_ho_tro = @id;";
        var tickets = await QueryAsync(sql, ReadTicket, cancellationToken, new[] { CreateParameter("@id", id) });
        return tickets.FirstOrDefault();
    }

    public async Task<SupportTicketDto?> GetTicketByCodeAsync(string code, CancellationToken cancellationToken)
    {
        ValidateRequired(code, "code");

        var sql = TicketSelectSql + " WHERE t.ma_phieu_ho_tro = @code;";
        var tickets = await QueryAsync(sql, ReadTicket, cancellationToken, new[] { CreateParameter("@code", code.Trim()) });
        return tickets.FirstOrDefault();
    }

    public Task<IReadOnlyList<SupportTicketDto>> GetTicketsByRequesterEmailAsync(string requesterEmail, CancellationToken cancellationToken)
    {
        ValidateRequired(requesterEmail, "requesterEmail");

        return GetTicketsAsync(
            status: null,
            priority: null,
            requesterId: null,
            requesterEmail: requesterEmail,
            assignedUserId: null,
            categoryId: null,
            query: null,
            cancellationToken);
    }

    public Task<IReadOnlyList<SupportMessageDto>> GetMessagesAsync(long ticketId, bool includeInternal, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_tin_nhan_phieu_ho_tro, id_phieu_ho_tro, id_nguoi_gui_tin_tu_auth, ten_hien_thi_nguoi_gui,
                   email_nguoi_gui,
                   noi_dung_tin_nhan, la_ghi_chu_noi_bo, ngay_tao
            FROM dbo.tin_nhan_phieu_ho_tro
            WHERE id_phieu_ho_tro = @ticketId
            """;

        var parameters = new List<DbParameter> { CreateParameter("@ticketId", ticketId) };
        if (!includeInternal)
        {
            sql += " AND la_ghi_chu_noi_bo = 0";
        }

        sql += " ORDER BY ngay_tao, id_tin_nhan_phieu_ho_tro;";
        return QueryAsync(sql, ReadMessage, cancellationToken, parameters);
    }

    public async Task<SupportTicketDto> CreateTicketAsync(CreateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Subject, "subject");
        ValidateRequired(request.Description, "description");

        var roleScope = NormalizeRoleScope(request.RequesterRoleScope);
        var priority = string.IsNullOrWhiteSpace(request.Priority)
            ? await GetCategoryDefaultPriorityAsync(request.CategoryId, cancellationToken)
            : NormalizePriority(request.Priority);

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @newTicket TABLE (id_phieu_ho_tro BIGINT);

            INSERT INTO dbo.phieu_ho_tro (
                ma_phieu_ho_tro,
                id_nguoi_gui_yeu_cau_tu_auth,
                ten_nguoi_gui,
                email_nguoi_gui,
                pham_vi_vai_tro_nguoi_gui,
                id_danh_muc_ho_tro,
                chu_de,
                mo_ta,
                trang_thai_hien_tai,
                muc_uu_tien,
                dia_diem_lien_quan,
                id_phong_lien_quan_tu_map,
                trang_tao_yeu_cau,
                id_don_vi_duoc_phan_cong_tu_content,
                id_nguoi_duoc_phan_cong_tu_auth
            )
            OUTPUT INSERTED.id_phieu_ho_tro INTO @newTicket
            VALUES (
                CONCAT(N'TEMP-', CONVERT(NVARCHAR(36), NEWID())),
                @requesterId,
                @requesterName,
                @requesterEmail,
                @requesterRoleScope,
                @categoryId,
                @subject,
                @description,
                N'NEW',
                @priority,
                @relatedLocation,
                @relatedRoomId,
                @sourcePage,
                @assignedUnitId,
                @assignedUserId
            );

            UPDATE t
            SET ma_phieu_ho_tro = CONCAT(N'SP-', FORMAT(t.ngay_tao, N'yyyyMMdd'), N'-', FORMAT(t.id_phieu_ho_tro, N'000000'))
            FROM dbo.phieu_ho_tro t
            INNER JOIN @newTicket n ON n.id_phieu_ho_tro = t.id_phieu_ho_tro;

            SELECT id_phieu_ho_tro FROM @newTicket;
            """;

        AddParameter(command, "@requesterId", request.RequesterIdFromAuth);
        AddParameter(command, "@requesterName", TrimToNull(request.RequesterName));
        AddParameter(command, "@requesterEmail", NormalizeEmailOrNull(request.RequesterEmail));
        AddParameter(command, "@requesterRoleScope", roleScope);
        AddParameter(command, "@categoryId", request.CategoryId);
        AddParameter(command, "@subject", request.Subject.Trim());
        AddParameter(command, "@description", request.Description.Trim());
        AddParameter(command, "@priority", priority);
        AddParameter(command, "@relatedLocation", TrimToNull(request.RelatedLocation));
        AddParameter(command, "@relatedRoomId", request.RelatedRoomIdFromMap);
        AddParameter(command, "@sourcePage", TrimToNull(request.SourcePage));
        AddParameter(command, "@assignedUnitId", request.AssignedUnitIdFromContent);
        AddParameter(command, "@assignedUserId", request.AssignedUserIdFromAuth);

        var id = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        return await GetTicketByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Created support ticket could not be loaded.");
    }

    public async Task<SupportMessageDto> AddMessageAsync(long ticketId, CreateSupportMessageRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Content, "content");

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.tin_nhan_phieu_ho_tro (
                id_phieu_ho_tro,
                id_nguoi_gui_tin_tu_auth,
                ten_hien_thi_nguoi_gui,
                email_nguoi_gui,
                noi_dung_tin_nhan,
                la_ghi_chu_noi_bo
            )
            OUTPUT INSERTED.id_tin_nhan_phieu_ho_tro
            VALUES (
                @ticketId,
                @senderId,
                @senderDisplayName,
                @senderEmail,
                @content,
                @internalNote
            );
            """;

        AddParameter(command, "@ticketId", ticketId);
        AddParameter(command, "@senderId", request.SenderIdFromAuth);
        AddParameter(command, "@senderDisplayName", TrimToNull(request.SenderDisplayName));
        AddParameter(command, "@senderEmail", NormalizeEmailOrNull(request.SenderEmail));
        AddParameter(command, "@content", request.Content.Trim());
        AddParameter(command, "@internalNote", request.InternalNote);

        var messageId = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        var messages = await QueryAsync(
            """
            SELECT id_tin_nhan_phieu_ho_tro, id_phieu_ho_tro, id_nguoi_gui_tin_tu_auth, ten_hien_thi_nguoi_gui,
                   email_nguoi_gui,
                   noi_dung_tin_nhan, la_ghi_chu_noi_bo, ngay_tao
            FROM dbo.tin_nhan_phieu_ho_tro
            WHERE id_tin_nhan_phieu_ho_tro = @messageId;
            """,
            ReadMessage,
            cancellationToken,
            new[] { CreateParameter("@messageId", messageId) });

        return messages.First();
    }

    public Task<IReadOnlyList<SupportAttachmentDto>> GetAttachmentsAsync(long ticketId, long? messageId, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_tep_dinh_kem, id_phieu_ho_tro, id_tin_nhan_phieu_ho_tro, cloudinary_public_id, secure_url,
                   loai_tai_nguyen, dinh_dang, ten_file_goc, content_type, kich_thuoc_byte, duong_dan_thu_muc,
                   ten_nguoi_tai_len, email_nguoi_tai_len, ngay_tao
            FROM dbo.tep_dinh_kem_phieu_ho_tro
            WHERE id_phieu_ho_tro = @ticketId
            """;

        var parameters = new List<DbParameter> { CreateParameter("@ticketId", ticketId) };
        if (messageId.HasValue)
        {
            sql += " AND id_tin_nhan_phieu_ho_tro = @messageId";
            parameters.Add(CreateParameter("@messageId", messageId.Value));
        }

        sql += " ORDER BY ngay_tao, id_tep_dinh_kem;";
        return QueryAsync(sql, ReadAttachment, cancellationToken, parameters);
    }

    public async Task<SupportAttachmentDto> AddAttachmentAsync(SupportAttachmentDto attachment, CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.tep_dinh_kem_phieu_ho_tro (
                id_phieu_ho_tro,
                id_tin_nhan_phieu_ho_tro,
                cloudinary_public_id,
                secure_url,
                loai_tai_nguyen,
                dinh_dang,
                ten_file_goc,
                content_type,
                kich_thuoc_byte,
                duong_dan_thu_muc,
                ten_nguoi_tai_len,
                email_nguoi_tai_len
            )
            OUTPUT INSERTED.id_tep_dinh_kem
            VALUES (
                @ticketId,
                @messageId,
                @publicId,
                @secureUrl,
                @resourceType,
                @format,
                @originalFileName,
                @contentType,
                @sizeBytes,
                @folderPath,
                @uploadedByName,
                @uploadedByEmail
            );
            """;

        AddParameter(command, "@ticketId", attachment.TicketId);
        AddParameter(command, "@messageId", attachment.MessageId);
        AddParameter(command, "@publicId", attachment.PublicId);
        AddParameter(command, "@secureUrl", attachment.SecureUrl);
        AddParameter(command, "@resourceType", attachment.ResourceType);
        AddParameter(command, "@format", TrimToNull(attachment.Format));
        AddParameter(command, "@originalFileName", attachment.OriginalFilename);
        AddParameter(command, "@contentType", TrimToNull(attachment.ContentType));
        AddParameter(command, "@sizeBytes", attachment.Bytes);
        AddParameter(command, "@folderPath", TrimToNull(attachment.FolderPath));
        AddParameter(command, "@uploadedByName", TrimToNull(attachment.UploadedByName));
        AddParameter(command, "@uploadedByEmail", NormalizeEmailOrNull(attachment.UploadedByEmail));

        var attachmentId = Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        var attachments = await QueryAsync(
            """
            SELECT id_tep_dinh_kem, id_phieu_ho_tro, id_tin_nhan_phieu_ho_tro, cloudinary_public_id, secure_url,
                   loai_tai_nguyen, dinh_dang, ten_file_goc, content_type, kich_thuoc_byte, duong_dan_thu_muc,
                   ten_nguoi_tai_len, email_nguoi_tai_len, ngay_tao
            FROM dbo.tep_dinh_kem_phieu_ho_tro
            WHERE id_tep_dinh_kem = @attachmentId;
            """,
            ReadAttachment,
            cancellationToken,
            new[] { CreateParameter("@attachmentId", attachmentId) });

        return attachments.First();
    }

    public async Task<SupportTicketDto?> UpdateTicketAsync(long ticketId, UpdateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        var assignments = new List<string>();
        var parameters = new List<DbParameter> { CreateParameter("@ticketId", ticketId) };

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = NormalizeStatus(request.Status);
            assignments.Add("trang_thai_hien_tai = @status");
            assignments.Add("ngay_giai_quyet = CASE WHEN @status IN (N'RESOLVED', N'CLOSED') THEN COALESCE(ngay_giai_quyet, SYSUTCDATETIME()) ELSE ngay_giai_quyet END");
            parameters.Add(CreateParameter("@status", status));
        }

        if (!string.IsNullOrWhiteSpace(request.Priority))
        {
            assignments.Add("muc_uu_tien = @priority");
            parameters.Add(CreateParameter("@priority", NormalizePriority(request.Priority)));
        }

        if (request.AssignedUnitIdFromContent.HasValue)
        {
            assignments.Add("id_don_vi_duoc_phan_cong_tu_content = @assignedUnitId");
            parameters.Add(CreateParameter("@assignedUnitId", request.AssignedUnitIdFromContent.Value));
        }

        if (request.AssignedUserIdFromAuth.HasValue)
        {
            assignments.Add("id_nguoi_duoc_phan_cong_tu_auth = @assignedUserId");
            parameters.Add(CreateParameter("@assignedUserId", request.AssignedUserIdFromAuth.Value));
        }

        if (assignments.Count == 0)
        {
            return await GetTicketByIdAsync(ticketId, cancellationToken);
        }

        var sql = $"""
            UPDATE dbo.phieu_ho_tro
            SET {string.Join(", ", assignments)},
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_phieu_ho_tro = @ticketId;
            """;

        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affected == 0)
        {
            return null;
        }

        return await GetTicketByIdAsync(ticketId, cancellationToken);
    }

    private async Task<string> GetCategoryDefaultPriorityAsync(long categoryId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT muc_uu_tien_mac_dinh
            FROM dbo.danh_muc_ho_tro
            WHERE id_danh_muc_ho_tro = @categoryId
              AND dang_hoat_dong = 1;
            """;
        AddParameter(command, "@categoryId", categoryId);

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is string priority ? NormalizePriority(priority) : "MEDIUM";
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

    private async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Support database is disabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Support database connection string is missing.");
        }

        if (!string.Equals(_options.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("support-service currently supports sqlserver provider.");
        }

        var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private const string TicketSelectSql = """
        SELECT
            t.id_phieu_ho_tro,
            t.ma_phieu_ho_tro,
            t.id_nguoi_gui_yeu_cau_tu_auth,
            t.ten_nguoi_gui,
            t.email_nguoi_gui,
            t.pham_vi_vai_tro_nguoi_gui,
            t.id_danh_muc_ho_tro,
            c.ten_danh_muc,
            t.chu_de,
            t.mo_ta,
            t.trang_thai_hien_tai,
            t.muc_uu_tien,
            t.dia_diem_lien_quan,
            t.id_phong_lien_quan_tu_map,
            t.trang_tao_yeu_cau,
            t.id_don_vi_duoc_phan_cong_tu_content,
            t.id_nguoi_duoc_phan_cong_tu_auth,
            t.ngay_tao,
            t.ngay_cap_nhat,
            t.ngay_giai_quyet
        FROM dbo.phieu_ho_tro t
        INNER JOIN dbo.danh_muc_ho_tro c ON c.id_danh_muc_ho_tro = t.id_danh_muc_ho_tro 
        """;

    private static SupportCategoryDto ReadCategory(DbDataReader reader)
    {
        return new SupportCategoryDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableString(reader, 2),
            GetNullableInt64(reader, 3),
            reader.GetString(4),
            reader.GetBoolean(5));
    }

    private static SupportTicketDto ReadTicket(DbDataReader reader)
    {
        return new SupportTicketDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableInt64(reader, 2),
            reader.GetString(5),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            reader.GetInt64(6),
            reader.GetString(7),
            reader.GetString(8),
            reader.GetString(9),
            reader.GetString(10),
            reader.GetString(11),
            GetNullableString(reader, 12),
            GetNullableInt64(reader, 13),
            GetNullableString(reader, 14),
            GetNullableInt64(reader, 15),
            GetNullableInt64(reader, 16),
            reader.GetDateTime(17),
            GetNullableDateTime(reader, 18),
            GetNullableDateTime(reader, 19));
    }

    private static SupportMessageDto ReadMessage(DbDataReader reader)
    {
        return new SupportMessageDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            GetNullableInt64(reader, 2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            reader.GetString(5),
            reader.GetBoolean(6),
            reader.GetDateTime(7));
    }

    private static SupportAttachmentDto ReadAttachment(DbDataReader reader)
    {
        return new SupportAttachmentDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            GetNullableInt64(reader, 2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            GetNullableString(reader, 6),
            reader.GetString(7),
            GetNullableString(reader, 8),
            reader.GetInt64(9),
            GetNullableString(reader, 10) ?? string.Empty,
            GetNullableString(reader, 11),
            GetNullableString(reader, 12),
            reader.GetDateTime(13));
    }

    private static DbParameter CreateParameter(string name, object? value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        command.Parameters.Add(CreateParameter(name, value));
    }

    private static string NormalizeStatus(string value)
    {
        var normalized = value.Trim().ToUpperInvariant();
        if (!AllowedStatuses.Contains(normalized))
        {
            throw new ArgumentException($"Invalid support ticket status: {value}");
        }

        return normalized;
    }

    private static string NormalizePriority(string value)
    {
        var normalized = value.Trim().ToUpperInvariant();
        if (!AllowedPriorities.Contains(normalized))
        {
            throw new ArgumentException($"Invalid support ticket priority: {value}");
        }

        return normalized;
    }

    private static string NormalizeRoleScope(string? value)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? "GUEST" : value.Trim().ToUpperInvariant();
        if (!AllowedRoleScopes.Contains(normalized))
        {
            throw new ArgumentException($"Invalid requester role scope: {value}");
        }

        return normalized;
    }

    private static void ValidateRequired(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{fieldName} is required.");
        }
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? NormalizeEmailOrNull(string? value)
    {
        var email = TrimToNull(value);
        return email?.ToLowerInvariant();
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
