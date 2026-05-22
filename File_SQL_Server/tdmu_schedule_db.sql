/*
    TDMU AI Chatbot - SCHEDULE DB
    Database: tdmu_schedule_db
    Chua hoc ky, mon hoc, lop hoc phan, lich hoc.
*/

IF DB_ID(N'tdmu_schedule_db') IS NULL
BEGIN
    CREATE DATABASE tdmu_schedule_db;
END
GO

USE tdmu_schedule_db;
GO

IF OBJECT_ID(N'dbo.lich_hoc', N'U') IS NOT NULL DROP TABLE dbo.lich_hoc;
IF OBJECT_ID(N'dbo.lop_hoc_phan', N'U') IS NOT NULL DROP TABLE dbo.lop_hoc_phan;
IF OBJECT_ID(N'dbo.mon_hoc', N'U') IS NOT NULL DROP TABLE dbo.mon_hoc;
IF OBJECT_ID(N'dbo.hoc_ky', N'U') IS NOT NULL DROP TABLE dbo.hoc_ky;
GO

CREATE TABLE dbo.hoc_ky (
    id_hoc_ky               BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_hoc_ky               NVARCHAR(50) NOT NULL,
    ten_hoc_ky              NVARCHAR(200) NOT NULL,
    ngay_bat_dau            DATE NOT NULL,
    ngay_ket_thuc           DATE NOT NULL,
    la_hoc_ky_hien_tai      BIT NOT NULL DEFAULT 0,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    CONSTRAINT UQ_hoc_ky_ma_hoc_ky UNIQUE (ma_hoc_ky)
);
GO

CREATE TABLE dbo.mon_hoc (
    id_mon_hoc              BIGINT IDENTITY(1,1) PRIMARY KEY,
    ma_mon_hoc              NVARCHAR(50) NOT NULL,
    ten_mon_hoc             NVARCHAR(300) NOT NULL,
    so_tin_chi              INT NULL,
    id_don_vi_quan_ly_tu_content BIGINT NULL,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    CONSTRAINT UQ_mon_hoc_ma_mon_hoc UNIQUE (ma_mon_hoc)
);
GO

CREATE TABLE dbo.lop_hoc_phan (
    id_lop_hoc_phan         BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_mon_hoc              BIGINT NOT NULL,
    id_hoc_ky               BIGINT NOT NULL,
    ma_lop_hoc_phan         NVARCHAR(50) NOT NULL,
    ma_lop                  NVARCHAR(50) NULL,
    id_giang_vien_tu_auth   BIGINT NULL,
    so_luong_sinh_vien_toi_da INT NULL,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    CONSTRAINT UQ_lop_hoc_phan UNIQUE (id_hoc_ky, ma_lop_hoc_phan),
    CONSTRAINT FK_lop_hoc_phan_mon_hoc FOREIGN KEY (id_mon_hoc) REFERENCES dbo.mon_hoc(id_mon_hoc),
    CONSTRAINT FK_lop_hoc_phan_hoc_ky FOREIGN KEY (id_hoc_ky) REFERENCES dbo.hoc_ky(id_hoc_ky)
);
GO

CREATE TABLE dbo.lich_hoc (
    id_lich_hoc             BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_lop_hoc_phan         BIGINT NOT NULL,
    id_phong_tu_map         BIGINT NOT NULL,
    ngay_hoc                DATE NULL,
    thu_trong_tuan          TINYINT NULL,
    gio_bat_dau             TIME NOT NULL,
    gio_ket_thuc            TIME NOT NULL,
    ngay_bat_dau            DATE NULL,
    ngay_ket_thuc           DATE NULL,
    ghi_chu                 NVARCHAR(1000) NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    id_nguoi_tao_tu_auth    BIGINT NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_lich_hoc_thu_trong_tuan CHECK (thu_trong_tuan BETWEEN 1 AND 7 OR thu_trong_tuan IS NULL),
    CONSTRAINT FK_lich_hoc_lop_hoc_phan FOREIGN KEY (id_lop_hoc_phan) REFERENCES dbo.lop_hoc_phan(id_lop_hoc_phan)
);
GO

CREATE INDEX IX_lich_hoc_tra_cuu ON dbo.lich_hoc(id_phong_tu_map, thu_trong_tuan, gio_bat_dau, gio_ket_thuc);
CREATE INDEX IX_lop_hoc_phan_mon_hoc ON dbo.lop_hoc_phan(id_mon_hoc);
CREATE INDEX IX_mon_hoc_id_don_vi_quan_ly_tu_content ON dbo.mon_hoc(id_don_vi_quan_ly_tu_content);
CREATE INDEX IX_lop_hoc_phan_id_giang_vien_tu_auth ON dbo.lop_hoc_phan(id_giang_vien_tu_auth);
CREATE INDEX IX_lich_hoc_id_phong_tu_map ON dbo.lich_hoc(id_phong_tu_map);
CREATE INDEX IX_lich_hoc_id_nguoi_tao_tu_auth ON dbo.lich_hoc(id_nguoi_tao_tu_auth);
GO
