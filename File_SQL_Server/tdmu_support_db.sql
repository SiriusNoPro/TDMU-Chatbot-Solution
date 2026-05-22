/*
    TDMU AI Chatbot - SUPPORT DB
    Database: tdmu_support_db
    Chua danh muc ho tro, phieu ho tro, tin nhan ticket.
*/

IF DB_ID(N'tdmu_support_db') IS NULL
BEGIN
    CREATE DATABASE tdmu_support_db;
END
GO

USE tdmu_support_db;
GO

IF OBJECT_ID(N'dbo.nhat_ky_phan_hoi', N'U') IS NOT NULL DROP TABLE dbo.nhat_ky_phan_hoi;
IF OBJECT_ID(N'dbo.phan_hoi_he_thong', N'U') IS NOT NULL DROP TABLE dbo.phan_hoi_he_thong;
IF OBJECT_ID(N'dbo.tep_dinh_kem_phieu_ho_tro', N'U') IS NOT NULL DROP TABLE dbo.tep_dinh_kem_phieu_ho_tro;
IF OBJECT_ID(N'dbo.tin_nhan_phieu_ho_tro', N'U') IS NOT NULL DROP TABLE dbo.tin_nhan_phieu_ho_tro;
IF OBJECT_ID(N'dbo.phieu_ho_tro', N'U') IS NOT NULL DROP TABLE dbo.phieu_ho_tro;
IF OBJECT_ID(N'dbo.danh_muc_ho_tro', N'U') IS NOT NULL DROP TABLE dbo.danh_muc_ho_tro;
GO

CREATE TABLE dbo.danh_muc_ho_tro (
    id_danh_muc_ho_tro              BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_danh_muc                    NVARCHAR(200) NOT NULL,
    mo_ta                           NVARCHAR(1000) NULL,
    id_don_vi_xu_ly_tu_content      BIGINT NULL,
    muc_uu_tien_mac_dinh            NVARCHAR(20) NOT NULL DEFAULT N'MEDIUM',
    id_nguoi_tao_tu_auth            BIGINT NULL,
    dang_hoat_dong                  BIT NOT NULL DEFAULT 1,
    CONSTRAINT CK_danh_muc_ho_tro_muc_uu_tien_mac_dinh CHECK (muc_uu_tien_mac_dinh IN (N'LOW', N'MEDIUM', N'HIGH', N'URGENT'))
);
GO

CREATE TABLE dbo.phieu_ho_tro (
    id_phieu_ho_tro                 BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_phieu_ho_tro                 NVARCHAR(50) NOT NULL,
    id_nguoi_gui_yeu_cau_tu_auth    BIGINT NULL,
    pham_vi_vai_tro_nguoi_gui       NVARCHAR(30) NOT NULL DEFAULT N'GUEST',
    ten_nguoi_gui                   NVARCHAR(200) NULL,
    email_nguoi_gui                 NVARCHAR(200) NULL,
    id_danh_muc_ho_tro              BIGINT NOT NULL,
    chu_de                          NVARCHAR(300) NOT NULL,
    mo_ta                           NVARCHAR(MAX) NOT NULL,
    trang_thai_hien_tai             NVARCHAR(30) NOT NULL DEFAULT N'NEW',
    muc_uu_tien                     NVARCHAR(20) NOT NULL DEFAULT N'MEDIUM',
    dia_diem_lien_quan              NVARCHAR(300) NULL,
    id_phong_lien_quan_tu_map       BIGINT NULL,
    trang_tao_yeu_cau               NVARCHAR(100) NULL,
    id_don_vi_duoc_phan_cong_tu_content BIGINT NULL,
    id_nguoi_duoc_phan_cong_tu_auth BIGINT NULL,
    ngay_tao                        DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat                   DATETIME2 NULL,
    ngay_giai_quyet                 DATETIME2 NULL,
    CONSTRAINT UQ_phieu_ho_tro_ma_phieu_ho_tro UNIQUE (ma_phieu_ho_tro),
    CONSTRAINT CK_phieu_ho_tro_trang_thai_hien_tai CHECK (trang_thai_hien_tai IN (N'NEW', N'OPEN', N'IN_PROGRESS', N'RESOLVED', N'CLOSED', N'CANCELLED')),
    CONSTRAINT CK_phieu_ho_tro_muc_uu_tien CHECK (muc_uu_tien IN (N'LOW', N'MEDIUM', N'HIGH', N'URGENT')),
    CONSTRAINT CK_phieu_ho_tro_pham_vi_vai_tro_nguoi_gui CHECK (pham_vi_vai_tro_nguoi_gui IN (N'GUEST', N'STUDENT', N'STAFF', N'ADMIN')),
    CONSTRAINT FK_phieu_ho_tro_danh_muc FOREIGN KEY (id_danh_muc_ho_tro) REFERENCES dbo.danh_muc_ho_tro(id_danh_muc_ho_tro)
);
GO

CREATE TABLE dbo.tin_nhan_phieu_ho_tro (
    id_tin_nhan_phieu_ho_tro        BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_phieu_ho_tro                 BIGINT NOT NULL,
    id_nguoi_gui_tin_tu_auth        BIGINT NULL,
    ten_hien_thi_nguoi_gui          NVARCHAR(200) NULL,
    email_nguoi_gui                 NVARCHAR(200) NULL,
    noi_dung_tin_nhan               NVARCHAR(MAX) NOT NULL,
    la_ghi_chu_noi_bo               BIT NOT NULL DEFAULT 0,
    ngay_tao                        DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_tin_nhan_phieu_ho_tro_phieu FOREIGN KEY (id_phieu_ho_tro) REFERENCES dbo.phieu_ho_tro(id_phieu_ho_tro)
);
GO

CREATE TABLE dbo.tep_dinh_kem_phieu_ho_tro (
    id_tep_dinh_kem                 BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_phieu_ho_tro                 BIGINT NOT NULL,
    id_tin_nhan_phieu_ho_tro        BIGINT NULL,
    cloudinary_public_id            NVARCHAR(300) NOT NULL,
    secure_url                      NVARCHAR(1200) NOT NULL,
    loai_tai_nguyen                 NVARCHAR(50) NOT NULL,
    dinh_dang                       NVARCHAR(50) NULL,
    ten_file_goc                    NVARCHAR(300) NOT NULL,
    content_type                    NVARCHAR(200) NULL,
    kich_thuoc_byte                 BIGINT NOT NULL,
    duong_dan_thu_muc               NVARCHAR(400) NOT NULL,
    ten_nguoi_tai_len               NVARCHAR(200) NULL,
    email_nguoi_tai_len             NVARCHAR(200) NULL,
    ngay_tao                        DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_tep_dinh_kem_phieu_ho_tro_phieu FOREIGN KEY (id_phieu_ho_tro) REFERENCES dbo.phieu_ho_tro(id_phieu_ho_tro),
    CONSTRAINT FK_tep_dinh_kem_phieu_ho_tro_tin_nhan FOREIGN KEY (id_tin_nhan_phieu_ho_tro) REFERENCES dbo.tin_nhan_phieu_ho_tro(id_tin_nhan_phieu_ho_tro)
);
GO

CREATE TABLE dbo.phan_hoi_he_thong (
    id_phan_hoi                      BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_phan_hoi                      NVARCHAR(50) NOT NULL,
    tieu_de                          NVARCHAR(300) NOT NULL,
    noi_dung                         NVARCHAR(MAX) NOT NULL,
    module_lien_quan                 NVARCHAR(50) NOT NULL DEFAULT N'GENERAL',
    loai_phan_hoi                    NVARCHAR(30) NOT NULL DEFAULT N'FEEDBACK',
    diem_danh_gia                    DECIMAL(3,1) NULL,
    muc_uu_tien                      NVARCHAR(20) NOT NULL DEFAULT N'MEDIUM',
    trang_thai                       NVARCHAR(30) NOT NULL DEFAULT N'NEW',
    id_nguoi_gui_tu_auth             BIGINT NULL,
    ten_nguoi_gui                    NVARCHAR(200) NULL,
    email_nguoi_gui                  NVARCHAR(200) NULL,
    id_nguoi_duoc_phan_cong_tu_auth  BIGINT NULL,
    id_phieu_ho_tro_lien_quan        BIGINT NULL,
    ngay_tao                         DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat                    DATETIME2 NULL,
    ngay_xu_ly                       DATETIME2 NULL,
    CONSTRAINT UQ_phan_hoi_he_thong_ma_phan_hoi UNIQUE (ma_phan_hoi),
    CONSTRAINT CK_phan_hoi_he_thong_loai_phan_hoi CHECK (loai_phan_hoi IN (N'FEEDBACK', N'BUG', N'FEATURE_REQUEST', N'RATING', N'INTERNAL')),
    CONSTRAINT CK_phan_hoi_he_thong_muc_uu_tien CHECK (muc_uu_tien IN (N'LOW', N'MEDIUM', N'HIGH', N'URGENT')),
    CONSTRAINT CK_phan_hoi_he_thong_trang_thai CHECK (trang_thai IN (N'NEW', N'IN_PROGRESS', N'RESPONDED', N'RESOLVED', N'CLOSED')),
    CONSTRAINT CK_phan_hoi_he_thong_diem_danh_gia CHECK (diem_danh_gia IS NULL OR (diem_danh_gia >= 1 AND diem_danh_gia <= 5)),
    CONSTRAINT FK_phan_hoi_he_thong_phieu_ho_tro FOREIGN KEY (id_phieu_ho_tro_lien_quan) REFERENCES dbo.phieu_ho_tro(id_phieu_ho_tro)
);
GO

CREATE TABLE dbo.nhat_ky_phan_hoi (
    id_nhat_ky_phan_hoi              BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_phan_hoi                      BIGINT NOT NULL,
    id_nguoi_thuc_hien_tu_auth       BIGINT NULL,
    ten_nguoi_thuc_hien              NVARCHAR(200) NULL,
    hanh_dong                        NVARCHAR(50) NOT NULL,
    noi_dung                         NVARCHAR(MAX) NULL,
    ngay_tao                         DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_nhat_ky_phan_hoi_phan_hoi FOREIGN KEY (id_phan_hoi) REFERENCES dbo.phan_hoi_he_thong(id_phan_hoi)
);
GO

CREATE INDEX IX_phieu_ho_tro_trang_thai_hien_tai_ngay_tao ON dbo.phieu_ho_tro(trang_thai_hien_tai, ngay_tao);
CREATE INDEX IX_phieu_ho_tro_id_danh_muc_ho_tro ON dbo.phieu_ho_tro(id_danh_muc_ho_tro);
CREATE INDEX IX_danh_muc_ho_tro_id_don_vi_xu_ly_tu_content ON dbo.danh_muc_ho_tro(id_don_vi_xu_ly_tu_content);
CREATE INDEX IX_danh_muc_ho_tro_id_nguoi_tao_tu_auth ON dbo.danh_muc_ho_tro(id_nguoi_tao_tu_auth);
CREATE INDEX IX_phieu_ho_tro_id_nguoi_gui_yeu_cau_tu_auth ON dbo.phieu_ho_tro(id_nguoi_gui_yeu_cau_tu_auth);
CREATE INDEX IX_phieu_ho_tro_id_phong_lien_quan_tu_map ON dbo.phieu_ho_tro(id_phong_lien_quan_tu_map);
CREATE INDEX IX_phieu_ho_tro_id_don_vi_duoc_phan_cong_tu_content ON dbo.phieu_ho_tro(id_don_vi_duoc_phan_cong_tu_content);
CREATE INDEX IX_phieu_ho_tro_id_nguoi_duoc_phan_cong_tu_auth ON dbo.phieu_ho_tro(id_nguoi_duoc_phan_cong_tu_auth);
CREATE INDEX IX_tin_nhan_phieu_ho_tro_id_nguoi_gui_tin_tu_auth ON dbo.tin_nhan_phieu_ho_tro(id_nguoi_gui_tin_tu_auth);
CREATE INDEX IX_tep_dinh_kem_phieu_ho_tro_ticket ON dbo.tep_dinh_kem_phieu_ho_tro(id_phieu_ho_tro, ngay_tao);
CREATE INDEX IX_tep_dinh_kem_phieu_ho_tro_message ON dbo.tep_dinh_kem_phieu_ho_tro(id_tin_nhan_phieu_ho_tro, ngay_tao);
CREATE INDEX IX_phan_hoi_he_thong_trang_thai_ngay_tao ON dbo.phan_hoi_he_thong(trang_thai, ngay_tao);
CREATE INDEX IX_phan_hoi_he_thong_module_loai ON dbo.phan_hoi_he_thong(module_lien_quan, loai_phan_hoi);
CREATE INDEX IX_phan_hoi_he_thong_id_nguoi_gui_tu_auth ON dbo.phan_hoi_he_thong(id_nguoi_gui_tu_auth);
CREATE INDEX IX_nhat_ky_phan_hoi_id_phan_hoi ON dbo.nhat_ky_phan_hoi(id_phan_hoi, ngay_tao);
GO
