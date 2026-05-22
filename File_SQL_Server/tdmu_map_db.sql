/*
    TDMU AI Chatbot - MAP DB (UPDATED)
    Database: tdmu_map_db
    Chua du lieu ban do, toa nha, tang, diem, phong, POI, tuyen duong.
*/

IF DB_ID(N'tdmu_map_db') IS NULL
BEGIN
    CREATE DATABASE tdmu_map_db;
END
GO

USE tdmu_map_db;
GO

IF OBJECT_ID(N'dbo.vw_tra_cuu_phong', N'V') IS NOT NULL DROP VIEW dbo.vw_tra_cuu_phong;
GO
IF OBJECT_ID(N'dbo.tuyen_duong_ban_do', N'U') IS NOT NULL DROP TABLE dbo.tuyen_duong_ban_do;
IF OBJECT_ID(N'dbo.diem_quan_tam', N'U') IS NOT NULL DROP TABLE dbo.diem_quan_tam;
IF OBJECT_ID(N'dbo.vung_ban_do', N'U') IS NOT NULL DROP TABLE dbo.vung_ban_do;
IF OBJECT_ID(N'dbo.phong', N'U') IS NOT NULL DROP TABLE dbo.phong;
IF OBJECT_ID(N'dbo.diem_ban_do', N'U') IS NOT NULL DROP TABLE dbo.diem_ban_do;
IF OBJECT_ID(N'dbo.tang_toa_nha', N'U') IS NOT NULL DROP TABLE dbo.tang_toa_nha;
IF OBJECT_ID(N'dbo.toa_nha', N'U') IS NOT NULL DROP TABLE dbo.toa_nha;
IF OBJECT_ID(N'dbo.du_lieu_geojson_goc', N'U') IS NOT NULL DROP TABLE dbo.du_lieu_geojson_goc;
GO

CREATE TABLE dbo.du_lieu_geojson_goc (
    id_dong_geojson                         BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_tap_tin_nguon                      NVARCHAR(260) NOT NULL,
    ma_dot_import                          NVARCHAR(100) NULL,
    phien_ban_du_lieu                      NVARCHAR(50) NULL,
    ghi_chu_import                         NVARCHAR(500) NULL,
    id_feature_nguon                       NVARCHAR(100) NULL,
    loai_hinh_hoc                          NVARCHAR(30)  NOT NULL,
    ten_goc                                NVARCHAR(300) NULL,
    gio_hoat_dong                          NVARCHAR(100) NULL,
    mo_ta_chuc_nang                        NVARCHAR(MAX) NULL,
    ten_diem_dau                           NVARCHAR(300) NULL,
    ten_diem_cuoi                          NVARCHAR(300) NULL,
    thong_tin_tuyen_duong                  NVARCHAR(500) NULL,
    trong_so_met                           DECIMAL(18,6) NULL,
    don_vi_trong_so                        NVARCHAR(30) NULL,
    cong_thuc_trong_so                     NVARCHAR(500) NULL,
    nguong_bat_dinh_met                    DECIMAL(18,6) NULL,
    chi_so_tach                            INT NULL,
    so_luong_ung_vien_tach                 INT NULL,
    khoang_cach_diem_dau_den_nguon_met     DECIMAL(18,6) NULL,
    khoang_cach_diem_cuoi_den_nguon_met    DECIMAL(18,6) NULL,
    thuoc_tinh_json                        NVARCHAR(MAX) NULL,
    hinh_hoc_json                          NVARCHAR(MAX) NULL,
    id_nguoi_import_tu_auth                BIGINT NULL,
    ngay_nhap                              DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.toa_nha (
    id_toa_nha              BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_toa_nha              NVARCHAR(50) NULL,
    ten_toa_nha             NVARCHAR(200) NOT NULL,
    khu_trong_truong        NVARCHAR(100) NULL,
    mo_ta                   NVARCHAR(1000) NULL,
    id_don_vi_quan_ly_tu_content BIGINT NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL
);
GO

CREATE TABLE dbo.tang_toa_nha (
    id_tang                 BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_toa_nha              BIGINT NOT NULL,
    so_tang                 INT NULL,
    ten_tang                NVARCHAR(100) NOT NULL,
    mo_ta                   NVARCHAR(500) NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_tang_toa_nha_toa_nha FOREIGN KEY (id_toa_nha) REFERENCES dbo.toa_nha(id_toa_nha)
);
GO

CREATE TABLE dbo.diem_ban_do (
    id_diem_ban_do          BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_diem                NVARCHAR(300) NULL,
    ten_hien_thi            NVARCHAR(300) NULL,
    ten_thuoc_tinh_nguon    NVARCHAR(100) NULL,
    loai_diem               NVARCHAR(50) NOT NULL,
    loai_diem_nguon         NVARCHAR(100) NULL,
    id_toa_nha              BIGINT NULL,
    id_tang                 BIGINT NULL,
    ma_phong                NVARCHAR(50) NULL,
    gio_hoat_dong           NVARCHAR(100) NULL,
    mo_ta_chuc_nang         NVARCHAR(MAX) NULL,
    vi_do                   DECIMAL(10,8) NULL,
    kinh_do                 DECIMAL(11,8) NULL,
    du_lieu_wkt_diem        NVARCHAR(MAX) NULL,
    id_dong_geojson_nguon   BIGINT NULL,
    hien_thi_cong_khai      BIT NOT NULL DEFAULT 1,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL,
    CONSTRAINT CK_diem_ban_do_loai_diem CHECK (loai_diem IN (N'ROOM', N'POI', N'OFFICE', N'GATE', N'PARKING', N'HALLWAY', N'SERVICE', N'LANDMARK', N'OTHER')),
    CONSTRAINT FK_diem_ban_do_toa_nha FOREIGN KEY (id_toa_nha) REFERENCES dbo.toa_nha(id_toa_nha),
    CONSTRAINT FK_diem_ban_do_tang FOREIGN KEY (id_tang) REFERENCES dbo.tang_toa_nha(id_tang),
    CONSTRAINT FK_diem_ban_do_geojson FOREIGN KEY (id_dong_geojson_nguon) REFERENCES dbo.du_lieu_geojson_goc(id_dong_geojson)
);
GO

CREATE TABLE dbo.phong (
    id_phong                BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_phong                NVARCHAR(50) NOT NULL,
    ten_phong               NVARCHAR(200) NULL,
    ten_nguon_geojson       NVARCHAR(300) NULL,
    id_toa_nha              BIGINT NULL,
    id_tang                 BIGINT NULL,
    id_diem_ban_do          BIGINT NULL,
    id_dong_geojson_nguon   BIGINT NULL,
    id_don_vi_quan_ly_tu_content BIGINT NULL,
    loai_phong              NVARCHAR(50) NULL,
    suc_chua                INT NULL,
    la_phong_giang_day      BIT NOT NULL DEFAULT 0,
    la_phong_can_bo         BIT NOT NULL DEFAULT 0,
    co_the_dat_cho          BIT NOT NULL DEFAULT 0,
    trang_thai_phong        NVARCHAR(30) NOT NULL DEFAULT N'ACTIVE',
    mo_ta_chuc_nang         NVARCHAR(MAX) NULL,
    gio_hoat_dong           NVARCHAR(100) NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL,
    CONSTRAINT CK_phong_trang_thai_phong CHECK (trang_thai_phong IN (N'ACTIVE', N'INACTIVE', N'MAINTENANCE')),
    CONSTRAINT FK_phong_toa_nha FOREIGN KEY (id_toa_nha) REFERENCES dbo.toa_nha(id_toa_nha),
    CONSTRAINT FK_phong_tang FOREIGN KEY (id_tang) REFERENCES dbo.tang_toa_nha(id_tang),
    CONSTRAINT FK_phong_diem_ban_do FOREIGN KEY (id_diem_ban_do) REFERENCES dbo.diem_ban_do(id_diem_ban_do),
    CONSTRAINT FK_phong_geojson FOREIGN KEY (id_dong_geojson_nguon) REFERENCES dbo.du_lieu_geojson_goc(id_dong_geojson)
);
GO

CREATE TABLE dbo.vung_ban_do (
    id_vung_ban_do          BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_vung                NVARCHAR(300) NULL,
    ten_hien_thi            NVARCHAR(300) NULL,
    loai_vung               NVARCHAR(50) NOT NULL DEFAULT N'AREA',
    id_toa_nha              BIGINT NULL,
    id_don_vi_lien_quan_tu_content BIGINT NULL,
    gio_hoat_dong           NVARCHAR(100) NULL,
    mo_ta_chuc_nang         NVARCHAR(MAX) NULL,
    du_lieu_wkt_vung        NVARCHAR(MAX) NOT NULL,
    id_dong_geojson_nguon   BIGINT NULL,
    mo_ta                   NVARCHAR(1000) NULL,
    hien_thi_cong_khai      BIT NOT NULL DEFAULT 1,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_vung_ban_do_toa_nha FOREIGN KEY (id_toa_nha) REFERENCES dbo.toa_nha(id_toa_nha),
    CONSTRAINT FK_vung_ban_do_geojson FOREIGN KEY (id_dong_geojson_nguon) REFERENCES dbo.du_lieu_geojson_goc(id_dong_geojson)
);
GO

CREATE TABLE dbo.diem_quan_tam (
    id_diem_quan_tam             BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_diem_quan_tam            NVARCHAR(300) NOT NULL,
    loai_diem_quan_tam           NVARCHAR(50) NOT NULL,
    id_diem_ban_do               BIGINT NULL,
    id_vung_ban_do               BIGINT NULL,
    id_don_vi_lien_quan_tu_content BIGINT NULL,
    mo_ta                        NVARCHAR(1000) NULL,
    hien_thi_cong_khai           BIT NOT NULL DEFAULT 1,
    dang_hoat_dong               BIT NOT NULL DEFAULT 1,
    ngay_tao                     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_diem_quan_tam_diem_ban_do FOREIGN KEY (id_diem_ban_do) REFERENCES dbo.diem_ban_do(id_diem_ban_do),
    CONSTRAINT FK_diem_quan_tam_vung_ban_do FOREIGN KEY (id_vung_ban_do) REFERENCES dbo.vung_ban_do(id_vung_ban_do)
);
GO

CREATE TABLE dbo.tuyen_duong_ban_do (
    id_tuyen_duong                         BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_tuyen_duong                        NVARCHAR(300) NULL,
    id_diem_dau                           BIGINT NULL,
    id_diem_cuoi                          BIGINT NULL,
    ten_diem_dau_lien_ket                 NVARCHAR(300) NULL,
    ten_diem_cuoi_lien_ket                NVARCHAR(300) NULL,
    khoang_cach_met                       DECIMAL(18,6) NULL,
    phuong_thuc_di_chuyen                 NVARCHAR(30) NOT NULL DEFAULT N'WALK',
    thong_tin_tuyen_duong                 NVARCHAR(500) NULL,
    don_vi_trong_so                       NVARCHAR(30) NULL,
    cong_thuc_trong_so                    NVARCHAR(500) NULL,
    snap_tolerance_m                      DECIMAL(18,6) NULL,
    nguong_bat_dinh_met                   DECIMAL(18,6) NULL,
    chi_so_tach                           INT NULL,
    so_luong_ung_vien_tach                INT NULL,
    khoang_cach_diem_dau_den_duong_nguon_met DECIMAL(18,6) NULL,
    khoang_cach_diem_cuoi_den_duong_nguon_met DECIMAL(18,6) NULL,
    du_lieu_wkt_duong                     NVARCHAR(MAX) NULL,
    id_dong_geojson_nguon                 BIGINT NULL,
    dang_hoat_dong                        BIT NOT NULL DEFAULT 1,
    ngay_tao                              DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_tuyen_duong_ban_do_diem_dau FOREIGN KEY (id_diem_dau) REFERENCES dbo.diem_ban_do(id_diem_ban_do),
    CONSTRAINT FK_tuyen_duong_ban_do_diem_cuoi FOREIGN KEY (id_diem_cuoi) REFERENCES dbo.diem_ban_do(id_diem_ban_do),
    CONSTRAINT FK_tuyen_duong_ban_do_geojson FOREIGN KEY (id_dong_geojson_nguon) REFERENCES dbo.du_lieu_geojson_goc(id_dong_geojson)
);
GO

CREATE INDEX IX_du_lieu_geojson_goc_loai_hinh_hoc ON dbo.du_lieu_geojson_goc(loai_hinh_hoc);
CREATE INDEX IX_du_lieu_geojson_goc_ma_dot_import ON dbo.du_lieu_geojson_goc(ma_dot_import);
CREATE INDEX IX_du_lieu_geojson_goc_id_nguoi_import_tu_auth ON dbo.du_lieu_geojson_goc(id_nguoi_import_tu_auth);
CREATE INDEX IX_toa_nha_id_don_vi_quan_ly_tu_content ON dbo.toa_nha(id_don_vi_quan_ly_tu_content);
CREATE INDEX IX_diem_ban_do_ten_diem ON dbo.diem_ban_do(ten_diem);
CREATE INDEX IX_diem_ban_do_loai_diem ON dbo.diem_ban_do(loai_diem);
CREATE INDEX IX_phong_ma_phong ON dbo.phong(ma_phong);
CREATE INDEX IX_phong_id_dong_geojson_nguon ON dbo.phong(id_dong_geojson_nguon);
CREATE INDEX IX_phong_id_don_vi_quan_ly_tu_content ON dbo.phong(id_don_vi_quan_ly_tu_content);
CREATE INDEX IX_vung_ban_do_id_dong_geojson_nguon ON dbo.vung_ban_do(id_dong_geojson_nguon);
CREATE INDEX IX_vung_ban_do_id_don_vi_lien_quan_tu_content ON dbo.vung_ban_do(id_don_vi_lien_quan_tu_content);
CREATE INDEX IX_diem_quan_tam_id_don_vi_lien_quan_tu_content ON dbo.diem_quan_tam(id_don_vi_lien_quan_tu_content);
CREATE INDEX IX_tuyen_duong_ban_do_ten_lien_ket ON dbo.tuyen_duong_ban_do(ten_diem_dau_lien_ket, ten_diem_cuoi_lien_ket);
GO

CREATE VIEW dbo.vw_tra_cuu_phong AS
SELECT
    r.id_phong,
    r.ma_phong,
    r.ten_phong,
    r.ten_nguon_geojson,
    r.loai_phong,
    r.suc_chua,
    r.la_phong_giang_day,
    r.la_phong_can_bo,
    r.trang_thai_phong,
    b.ma_toa_nha,
    b.ten_toa_nha,
    f.so_tang,
    f.ten_tang,
    n.ten_diem,
    n.ten_hien_thi,
    n.vi_do,
    n.kinh_do,
    n.gio_hoat_dong,
    COALESCE(r.mo_ta_chuc_nang, n.mo_ta_chuc_nang) AS mo_ta_chuc_nang
FROM dbo.phong r
LEFT JOIN dbo.toa_nha b ON r.id_toa_nha = b.id_toa_nha
LEFT JOIN dbo.tang_toa_nha f ON r.id_tang = f.id_tang
LEFT JOIN dbo.diem_ban_do n ON r.id_diem_ban_do = n.id_diem_ban_do;
GO
