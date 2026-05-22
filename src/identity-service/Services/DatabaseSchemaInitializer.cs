using Microsoft.Data.SqlClient;

namespace identity_service.Services;

public sealed class DatabaseSchemaInitializer
{
    private readonly DatabaseOptions _options;

    public DatabaseSchemaInitializer(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            return;
        }

        if (!string.Equals(_options.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await using var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = IdentityInfrastructureSql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private const string IdentityInfrastructureSql = """
        IF OBJECT_ID(N'dbo.nhat_ky_he_thong_auth', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.nhat_ky_he_thong_auth (
                id_nhat_ky BIGINT IDENTITY(1,1) PRIMARY KEY,
                id_nguoi_dung BIGINT NULL,
                hanh_dong NVARCHAR(100) NOT NULL,
                chi_tiet NVARCHAR(1000) NULL,
                dia_chi_ip NVARCHAR(100) NULL,
                user_agent NVARCHAR(500) NULL,
                ngay_tao DATETIME2 NOT NULL CONSTRAINT DF_nhat_ky_he_thong_auth_ngay_tao DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_nhat_ky_he_thong_auth_nguoi_dung FOREIGN KEY (id_nguoi_dung) REFERENCES dbo.nguoi_dung(id_nguoi_dung)
            );
        END;

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_nhat_ky_he_thong_auth_user_created' AND object_id = OBJECT_ID(N'dbo.nhat_ky_he_thong_auth'))
        BEGIN
            CREATE INDEX IX_nhat_ky_he_thong_auth_user_created ON dbo.nhat_ky_he_thong_auth(id_nguoi_dung, ngay_tao DESC);
        END;

        IF OBJECT_ID(N'dbo.token_thu_hoi', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.token_thu_hoi (
                id_token_thu_hoi BIGINT IDENTITY(1,1) PRIMARY KEY,
                jti NVARCHAR(100) NOT NULL,
                id_nguoi_dung BIGINT NULL,
                ly_do NVARCHAR(200) NULL,
                ngay_het_han DATETIME2 NOT NULL,
                ngay_tao DATETIME2 NOT NULL CONSTRAINT DF_token_thu_hoi_ngay_tao DEFAULT SYSUTCDATETIME(),
                CONSTRAINT UQ_token_thu_hoi_jti UNIQUE (jti),
                CONSTRAINT FK_token_thu_hoi_nguoi_dung FOREIGN KEY (id_nguoi_dung) REFERENCES dbo.nguoi_dung(id_nguoi_dung)
            );
        END;

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_token_thu_hoi_jti' AND object_id = OBJECT_ID(N'dbo.token_thu_hoi'))
        BEGIN
            CREATE INDEX IX_token_thu_hoi_jti ON dbo.token_thu_hoi(jti);
        END;

        DECLARE @studentRoleId INT = (
            SELECT TOP 1 id_vai_tro
            FROM dbo.vai_tro
            WHERE ma_vai_tro = N'STUDENT'
        );

        IF @studentRoleId IS NOT NULL
        BEGIN
            IF EXISTS (
                SELECT 1
                FROM dbo.nguoi_dung
                WHERE ten_dang_nhap = N'it.tester.student'
                   OR dia_chi_email = N'it.tester.student@student.tdmu.edu.vn'
            )
            BEGIN
                UPDATE dbo.nguoi_dung
                SET id_sso_ben_ngoai = N'local:it.tester.student@student.tdmu.edu.vn',
                    ten_dang_nhap = N'it.tester.student',
                    ho_ten = N'Sinh viên test CNTT',
                    dia_chi_email = N'it.tester.student@student.tdmu.edu.vn',
                    so_dien_thoai = N'0909123456',
                    mat_khau_hash = N'OQwHl2E/v/JSsG+vsVfcmpTtHA9OIPjKXozalaNBJ0U=',
                    mat_khau_salt = N'V8+lWlyzRQMr379DTf50DDl9P6PNdRg4nkumR59DY/M=',
                    id_vai_tro = @studentRoleId,
                    dang_hoat_dong = 1,
                    ngay_cap_nhat = SYSUTCDATETIME()
                WHERE ten_dang_nhap = N'it.tester.student'
                   OR dia_chi_email = N'it.tester.student@student.tdmu.edu.vn';
            END
            ELSE
            BEGIN
                INSERT INTO dbo.nguoi_dung (
                    id_sso_ben_ngoai,
                    ten_dang_nhap,
                    ho_ten,
                    dia_chi_email,
                    so_dien_thoai,
                    mat_khau_hash,
                    mat_khau_salt,
                    id_vai_tro,
                    dang_hoat_dong,
                    ngay_tao
                )
                VALUES (
                    N'local:it.tester.student@student.tdmu.edu.vn',
                    N'it.tester.student',
                    N'Sinh viên test CNTT',
                    N'it.tester.student@student.tdmu.edu.vn',
                    N'0909123456',
                    N'OQwHl2E/v/JSsG+vsVfcmpTtHA9OIPjKXozalaNBJ0U=',
                    N'V8+lWlyzRQMr379DTf50DDl9P6PNdRg4nkumR59DY/M=',
                    @studentRoleId,
                    1,
                    SYSUTCDATETIME()
                );
            END;
        END;
        """;
}
