using Microsoft.Data.SqlClient;

namespace support_service.Services;

public sealed class SupportSchemaMigrator
{
    private readonly DatabaseOptions _options;

    public SupportSchemaMigrator(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled ||
            string.IsNullOrWhiteSpace(_options.ConnectionString) ||
            !string.Equals(_options.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await using var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        var sql = """
            IF COL_LENGTH(N'dbo.phieu_ho_tro', N'ten_nguoi_gui') IS NULL
            BEGIN
                ALTER TABLE dbo.phieu_ho_tro ADD ten_nguoi_gui NVARCHAR(200) NULL;
            END;

            IF COL_LENGTH(N'dbo.phieu_ho_tro', N'email_nguoi_gui') IS NULL
            BEGIN
                ALTER TABLE dbo.phieu_ho_tro ADD email_nguoi_gui NVARCHAR(200) NULL;
            END;

            IF COL_LENGTH(N'dbo.tin_nhan_phieu_ho_tro', N'email_nguoi_gui') IS NULL
            BEGIN
                ALTER TABLE dbo.tin_nhan_phieu_ho_tro ADD email_nguoi_gui NVARCHAR(200) NULL;
            END;

            IF OBJECT_ID(N'dbo.tep_dinh_kem_phieu_ho_tro', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.tep_dinh_kem_phieu_ho_tro (
                    id_tep_dinh_kem BIGINT IDENTITY(1,1) PRIMARY KEY,
                    id_phieu_ho_tro BIGINT NOT NULL,
                    id_tin_nhan_phieu_ho_tro BIGINT NULL,
                    cloudinary_public_id NVARCHAR(300) NOT NULL,
                    secure_url NVARCHAR(1200) NOT NULL,
                    loai_tai_nguyen NVARCHAR(50) NOT NULL,
                    dinh_dang NVARCHAR(50) NULL,
                    ten_file_goc NVARCHAR(300) NOT NULL,
                    content_type NVARCHAR(200) NULL,
                    kich_thuoc_byte BIGINT NOT NULL,
                    duong_dan_thu_muc NVARCHAR(400) NOT NULL,
                    ten_nguoi_tai_len NVARCHAR(200) NULL,
                    email_nguoi_tai_len NVARCHAR(200) NULL,
                    ngay_tao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
                    CONSTRAINT FK_tep_dinh_kem_phieu_ho_tro_phieu FOREIGN KEY (id_phieu_ho_tro)
                        REFERENCES dbo.phieu_ho_tro(id_phieu_ho_tro),
                    CONSTRAINT FK_tep_dinh_kem_phieu_ho_tro_tin_nhan FOREIGN KEY (id_tin_nhan_phieu_ho_tro)
                        REFERENCES dbo.tin_nhan_phieu_ho_tro(id_tin_nhan_phieu_ho_tro)
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_tep_dinh_kem_phieu_ho_tro_ticket'
                  AND object_id = OBJECT_ID(N'dbo.tep_dinh_kem_phieu_ho_tro')
            )
            BEGIN
                CREATE INDEX IX_tep_dinh_kem_phieu_ho_tro_ticket
                    ON dbo.tep_dinh_kem_phieu_ho_tro(id_phieu_ho_tro, ngay_tao);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_tep_dinh_kem_phieu_ho_tro_message'
                  AND object_id = OBJECT_ID(N'dbo.tep_dinh_kem_phieu_ho_tro')
            )
            BEGIN
                CREATE INDEX IX_tep_dinh_kem_phieu_ho_tro_message
                    ON dbo.tep_dinh_kem_phieu_ho_tro(id_tin_nhan_phieu_ho_tro, ngay_tao);
            END;



            IF OBJECT_ID(N'dbo.nhat_ky_phieu_ho_tro', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.nhat_ky_phieu_ho_tro (
                    id_nhat_ky_phieu_ho_tro BIGINT IDENTITY(1,1) PRIMARY KEY,
                    id_phieu_ho_tro BIGINT NOT NULL,
                    id_nguoi_thuc_hien_tu_auth BIGINT NULL,
                    ten_nguoi_thuc_hien NVARCHAR(200) NULL,
                    hanh_dong NVARCHAR(80) NOT NULL,
                    noi_dung NVARCHAR(MAX) NULL,
                    ngay_tao DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
                    CONSTRAINT FK_nhat_ky_phieu_ho_tro_phieu FOREIGN KEY (id_phieu_ho_tro)
                        REFERENCES dbo.phieu_ho_tro(id_phieu_ho_tro)
                );
            END;

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_nhat_ky_phieu_ho_tro_ticket'
                  AND object_id = OBJECT_ID(N'dbo.nhat_ky_phieu_ho_tro')
            )
            BEGIN
                CREATE INDEX IX_nhat_ky_phieu_ho_tro_ticket
                    ON dbo.nhat_ky_phieu_ho_tro(id_phieu_ho_tro, ngay_tao);
            END;

            IF NOT EXISTS (SELECT 1 FROM dbo.danh_muc_ho_tro)
            BEGIN
                INSERT INTO dbo.danh_muc_ho_tro (ten_danh_muc, mo_ta, muc_uu_tien_mac_dinh, dang_hoat_dong)
                VALUES
                    (N'Vấn đề tài khoản', N'Hỗ trợ đăng nhập, quên mật khẩu, phân quyền tài khoản.', N'MEDIUM', 1),
                    (N'Tra cứu phòng học', N'Hỗ trợ tìm phòng học, phòng chức năng và bản đồ.', N'MEDIUM', 1),
                    (N'Báo lỗi hệ thống', N'Báo lỗi chatbot, map, cổng thông tin và các lỗi kỹ thuật.', N'HIGH', 1);
            END;
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
