using Microsoft.Data.SqlClient;

namespace content_service.Services;

public class DatabaseSchemaInitializer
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

        const string sql = """
            IF OBJECT_ID(N'dbo.tep_dinh_kem_noi_dung', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.tep_dinh_kem_noi_dung (
                    id_tep BIGINT IDENTITY(1,1) PRIMARY KEY,
                    loai_thuc_the NVARCHAR(50) NOT NULL,
                    id_thuc_the BIGINT NULL,
                    danh_muc_tep NVARCHAR(50) NULL,
                    ten_hien_thi NVARCHAR(255) NOT NULL,
                    ten_goc NVARCHAR(255) NOT NULL,
                    loai_noi_dung NVARCHAR(255) NULL,
                    kich_thuoc_bytes BIGINT NOT NULL,
                    cloudinary_public_id NVARCHAR(255) NOT NULL,
                    cloudinary_folder NVARCHAR(255) NULL,
                    duong_dan_tai_xuong NVARCHAR(1000) NOT NULL,
                    duong_dan_xem_truoc NVARCHAR(1000) NULL,
                    loai_tai_nguyen_cloudinary NVARCHAR(30) NULL,
                    metadata_json NVARCHAR(MAX) NULL,
                    id_nguoi_tao_tu_auth BIGINT NULL,
                    dang_hoat_dong BIT NOT NULL CONSTRAINT DF_tep_dinh_kem_noi_dung_hoat_dong DEFAULT(1),
                    ngay_tao DATETIME2 NOT NULL CONSTRAINT DF_tep_dinh_kem_noi_dung_ngay_tao DEFAULT SYSUTCDATETIME()
                );
                CREATE INDEX IX_tep_dinh_kem_noi_dung_thuc_the ON dbo.tep_dinh_kem_noi_dung(loai_thuc_the, id_thuc_the, dang_hoat_dong);
            END;

            IF OBJECT_ID(N'dbo.nhat_ky_kiem_toan_noi_dung', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.nhat_ky_kiem_toan_noi_dung (
                    id_nhat_ky BIGINT IDENTITY(1,1) PRIMARY KEY,
                    loai_thuc_the NVARCHAR(50) NOT NULL,
                    id_thuc_the BIGINT NULL,
                    hanh_dong NVARCHAR(100) NOT NULL,
                    mo_ta NVARCHAR(1000) NULL,
                    du_lieu_cu_json NVARCHAR(MAX) NULL,
                    du_lieu_moi_json NVARCHAR(MAX) NULL,
                    id_nguoi_thuc_hien_tu_auth BIGINT NULL,
                    ten_nguoi_thuc_hien NVARCHAR(255) NULL,
                    dia_chi_ip NVARCHAR(100) NULL,
                    user_agent NVARCHAR(1000) NULL,
                    ngay_tao DATETIME2 NOT NULL CONSTRAINT DF_nhat_ky_kiem_toan_noi_dung_ngay_tao DEFAULT SYSUTCDATETIME()
                );
                CREATE INDEX IX_nhat_ky_kiem_toan_noi_dung_lookup ON dbo.nhat_ky_kiem_toan_noi_dung(loai_thuc_the, id_thuc_the, ngay_tao DESC);
            END;

            IF OBJECT_ID(N'dbo.lich_su_phien_ban_noi_dung', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.lich_su_phien_ban_noi_dung (
                    id_phien_ban BIGINT IDENTITY(1,1) PRIMARY KEY,
                    loai_thuc_the NVARCHAR(50) NOT NULL,
                    id_thuc_the BIGINT NOT NULL,
                    so_phien_ban INT NOT NULL,
                    hanh_dong NVARCHAR(100) NOT NULL,
                    ghi_chu NVARCHAR(500) NULL,
                    du_lieu_json NVARCHAR(MAX) NOT NULL,
                    id_nguoi_tao_tu_auth BIGINT NULL,
                    ngay_tao DATETIME2 NOT NULL CONSTRAINT DF_lich_su_phien_ban_noi_dung_ngay_tao DEFAULT SYSUTCDATETIME(),
                    CONSTRAINT UQ_lich_su_phien_ban_noi_dung UNIQUE(loai_thuc_the, id_thuc_the, so_phien_ban)
                );
                CREATE INDEX IX_lich_su_phien_ban_noi_dung_lookup ON dbo.lich_su_phien_ban_noi_dung(loai_thuc_the, id_thuc_the, ngay_tao DESC);
            END;
            """;

        await using var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
