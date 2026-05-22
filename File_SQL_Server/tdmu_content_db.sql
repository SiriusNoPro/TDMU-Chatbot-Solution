/*
    TDMU AI Chatbot - CONTENT DB
    Database: tdmu_content_db
    Chứa nội dung công khai, FAQ, thủ tục, nhập học, đơn vị.
*/

IF DB_ID(N'tdmu_content_db') IS NULL
BEGIN
    CREATE DATABASE tdmu_content_db;
END
GO

USE tdmu_content_db;
GO

IF OBJECT_ID(N'dbo.cac_buoc_nhap_hoc', N'U') IS NOT NULL DROP TABLE dbo.cac_buoc_nhap_hoc;
IF OBJECT_ID(N'dbo.phuong_thuc_thanh_toan', N'U') IS NOT NULL DROP TABLE dbo.phuong_thuc_thanh_toan;
IF OBJECT_ID(N'dbo.chinh_sach_hoc_phi', N'U') IS NOT NULL DROP TABLE dbo.chinh_sach_hoc_phi;
IF OBJECT_ID(N'dbo.lich_nhap_hoc', N'U') IS NOT NULL DROP TABLE dbo.lich_nhap_hoc;
IF OBJECT_ID(N'dbo.danh_sach_nhap_hoc', N'U') IS NOT NULL DROP TABLE dbo.danh_sach_nhap_hoc;
IF OBJECT_ID(N'dbo.thu_tuc', N'U') IS NOT NULL DROP TABLE dbo.thu_tuc;
IF OBJECT_ID(N'dbo.danh_muc_thu_tuc', N'U') IS NOT NULL DROP TABLE dbo.danh_muc_thu_tuc;
IF OBJECT_ID(N'dbo.cau_hoi_thuong_gap', N'U') IS NOT NULL DROP TABLE dbo.cau_hoi_thuong_gap;
IF OBJECT_ID(N'dbo.danh_muc_cau_hoi_thuong_gap', N'U') IS NOT NULL DROP TABLE dbo.danh_muc_cau_hoi_thuong_gap;
IF OBJECT_ID(N'dbo.trang_noi_dung', N'U') IS NOT NULL DROP TABLE dbo.trang_noi_dung;
IF OBJECT_ID(N'dbo.don_vi_to_chuc', N'U') IS NOT NULL DROP TABLE dbo.don_vi_to_chuc;
GO

CREATE TABLE dbo.don_vi_to_chuc (
    id_don_vi               BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_don_vi               NVARCHAR(50) NULL,
    ten_don_vi              NVARCHAR(300) NOT NULL,
    loai_don_vi             NVARCHAR(50) NOT NULL,
    mo_ta                   NVARCHAR(1000) NULL,
    thong_tin_phong_lam_viec NVARCHAR(200) NULL,
    so_dien_thoai           NVARCHAR(30) NULL,
    dia_chi_email           NVARCHAR(200) NULL,
    duong_dan_website       NVARCHAR(300) NULL,
    gio_hoat_dong           NVARCHAR(100) NULL,
    hien_thi_cong_khai      BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    id_nguoi_cap_nhat_tu_auth BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL
);
GO

CREATE TABLE dbo.trang_noi_dung (
    id_trang                BIGINT IDENTITY(1,1) PRIMARY KEY,
    duong_dan_tinh          NVARCHAR(150) NOT NULL,
    tieu_de                 NVARCHAR(300) NOT NULL,
    tom_tat                 NVARCHAR(1000) NULL,
    noi_dung_markdown       NVARCHAR(MAX) NULL,
    nhom_noi_dung           NVARCHAR(50) NOT NULL,
    pham_vi_hien_thi        NVARCHAR(30) NOT NULL DEFAULT N'PUBLIC',
    trang_thai_xuat_ban     NVARCHAR(30) NOT NULL DEFAULT N'DRAFT',
    xuat_ban_tu             DATETIME2 NULL,
    xuat_ban_den            DATETIME2 NULL,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    id_nguoi_duyet_tu_auth  BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL,
    CONSTRAINT UQ_trang_noi_dung_duong_dan_tinh UNIQUE (duong_dan_tinh),
    CONSTRAINT CK_trang_noi_dung_pham_vi_hien_thi CHECK (pham_vi_hien_thi IN (N'PUBLIC', N'GUEST', N'AUTHENTICATED', N'STUDENT', N'STAFF', N'ADMIN')),
    CONSTRAINT CK_trang_noi_dung_trang_thai_xuat_ban CHECK (trang_thai_xuat_ban IN (N'DRAFT', N'PENDING', N'PUBLISHED', N'ARCHIVED'))
);
GO

CREATE TABLE dbo.danh_muc_cau_hoi_thuong_gap (
    id_danh_muc_faq         INT IDENTITY(1,1) PRIMARY KEY,
    ten_danh_muc            NVARCHAR(200) NOT NULL,
    ma_phan_he              NVARCHAR(50)  NOT NULL,
    mo_ta                   NVARCHAR(500) NULL,
    thu_tu_sap_xep          INT NOT NULL DEFAULT 0,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL
);
GO

CREATE TABLE dbo.cau_hoi_thuong_gap (
    id_faq                  BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_danh_muc_faq         INT NULL,
    cau_hoi                 NVARCHAR(1000) NOT NULL,
    cau_tra_loi             NVARCHAR(MAX) NOT NULL,
    ma_phan_he              NVARCHAR(50) NOT NULL,
    pham_vi_hien_thi        NVARCHAR(30) NOT NULL DEFAULT N'PUBLIC',
    thu_tu_sap_xep          INT NOT NULL DEFAULT 0,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    id_nguoi_duyet_tu_auth  BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL,
    CONSTRAINT CK_cau_hoi_thuong_gap_pham_vi_hien_thi CHECK (pham_vi_hien_thi IN (N'PUBLIC', N'GUEST', N'AUTHENTICATED', N'STUDENT', N'STAFF', N'ADMIN')),
    CONSTRAINT FK_cau_hoi_thuong_gap_danh_muc FOREIGN KEY (id_danh_muc_faq) REFERENCES dbo.danh_muc_cau_hoi_thuong_gap(id_danh_muc_faq)
);
GO

CREATE TABLE dbo.danh_muc_thu_tuc (
    id_danh_muc_thu_tuc     INT IDENTITY(1,1) PRIMARY KEY,
    ten_danh_muc            NVARCHAR(200) NOT NULL,
    mo_ta                   NVARCHAR(500) NULL,
    thu_tu_sap_xep          INT NOT NULL DEFAULT 0,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL
);
GO

CREATE TABLE dbo.thu_tuc (
    id_thu_tuc              BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_danh_muc_thu_tuc     INT NULL,
    ma_thu_tuc              NVARCHAR(50) NULL,
    ten_thu_tuc             NVARCHAR(300) NOT NULL,
    mo_ta_ngan              NVARCHAR(1000) NULL,
    cac_buoc_chi_tiet       NVARCHAR(MAX) NULL,
    ho_so_can_chuan_bi      NVARCHAR(MAX) NULL,
    id_don_vi_xu_ly         BIGINT NULL,
    dia_diem_thuc_hien      NVARCHAR(300) NULL,
    duong_dan_truc_tuyen    NVARCHAR(300) NULL,
    pham_vi_hien_thi        NVARCHAR(30) NOT NULL DEFAULT N'PUBLIC',
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    id_nguoi_duyet_tu_auth  BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL,
    CONSTRAINT CK_thu_tuc_pham_vi_hien_thi CHECK (pham_vi_hien_thi IN (N'PUBLIC', N'GUEST', N'AUTHENTICATED', N'STUDENT', N'STAFF', N'ADMIN')),
    CONSTRAINT FK_thu_tuc_danh_muc FOREIGN KEY (id_danh_muc_thu_tuc) REFERENCES dbo.danh_muc_thu_tuc(id_danh_muc_thu_tuc),
    CONSTRAINT FK_thu_tuc_don_vi FOREIGN KEY (id_don_vi_xu_ly) REFERENCES dbo.don_vi_to_chuc(id_don_vi)
);
GO

CREATE TABLE dbo.danh_sach_nhap_hoc (
    id_danh_sach_nhap_hoc   BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_danh_sach_nhap_hoc  NVARCHAR(300) NOT NULL,
    nam_khoa_tuyen          NVARCHAR(20) NULL,
    doi_tuong_ap_dung       NVARCHAR(100) NULL,
    mo_ta                   NVARCHAR(1000) NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL
);
GO

CREATE TABLE dbo.cac_buoc_nhap_hoc (
    id_buoc_nhap_hoc        BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_danh_sach_nhap_hoc   BIGINT NOT NULL,
    ten_buoc                NVARCHAR(300) NOT NULL,
    mo_ta_buoc              NVARCHAR(MAX) NULL,
    ho_so_can_chuan_bi      NVARCHAR(MAX) NULL,
    thong_tin_dia_diem      NVARCHAR(300) NULL,
    id_don_vi_phuc_vu       BIGINT NULL,
    thu_tu_sap_xep          INT NOT NULL DEFAULT 0,
    bat_buoc                BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_cac_buoc_nhap_hoc_danh_sach FOREIGN KEY (id_danh_sach_nhap_hoc) REFERENCES dbo.danh_sach_nhap_hoc(id_danh_sach_nhap_hoc),
    CONSTRAINT FK_cac_buoc_nhap_hoc_don_vi FOREIGN KEY (id_don_vi_phuc_vu) REFERENCES dbo.don_vi_to_chuc(id_don_vi)
);
GO

CREATE TABLE dbo.lich_nhap_hoc (
    id_lich_nhap_hoc        BIGINT IDENTITY(1,1) PRIMARY KEY,
    tieu_de                 NVARCHAR(300) NOT NULL,
    thoi_gian_bat_dau       DATETIME2 NOT NULL,
    thoi_gian_ket_thuc      DATETIME2 NULL,
    thong_tin_dia_diem      NVARCHAR(300) NULL,
    ghi_chu                 NVARCHAR(MAX) NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.chinh_sach_hoc_phi (
    id_chinh_sach_hoc_phi   BIGINT IDENTITY(1,1) PRIMARY KEY,
    tieu_de_chinh_sach      NVARCHAR(300) NOT NULL,
    nam_khoa_tuyen          NVARCHAR(20) NULL,
    ten_chuong_trinh        NVARCHAR(200) NULL,
    noi_dung_muc_phi        NVARCHAR(200) NULL,
    han_thanh_toan          DATETIME2 NULL,
    ghi_chu                 NVARCHAR(MAX) NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.phuong_thuc_thanh_toan (
    id_phuong_thuc_thanh_toan BIGINT IDENTITY(1,1) PRIMARY KEY,
    ten_phuong_thuc         NVARCHAR(200) NOT NULL,
    ten_don_vi_cung_cap     NVARCHAR(200) NULL,
    huong_dan               NVARCHAR(MAX) NULL,
    duong_dan_ho_tro        NVARCHAR(300) NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE INDEX IX_cau_hoi_thuong_gap_ma_phan_he_dang_hoat_dong ON dbo.cau_hoi_thuong_gap(ma_phan_he, dang_hoat_dong);
CREATE INDEX IX_thu_tuc_id_danh_muc_thu_tuc_dang_hoat_dong ON dbo.thu_tuc(id_danh_muc_thu_tuc, dang_hoat_dong);
CREATE INDEX IX_don_vi_to_chuc_loai_don_vi_hien_thi_cong_khai ON dbo.don_vi_to_chuc(loai_don_vi, hien_thi_cong_khai);
CREATE INDEX IX_trang_noi_dung_auth_refs ON dbo.trang_noi_dung(id_nguoi_tao_tu_auth, id_nguoi_duyet_tu_auth);
CREATE INDEX IX_cau_hoi_thuong_gap_auth_refs ON dbo.cau_hoi_thuong_gap(id_nguoi_tao_tu_auth, id_nguoi_duyet_tu_auth);
CREATE INDEX IX_thu_tuc_auth_refs ON dbo.thu_tuc(id_nguoi_tao_tu_auth, id_nguoi_duyet_tu_auth);
GO
