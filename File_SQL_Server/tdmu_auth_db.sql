/*
    TDMU AI Chatbot - AUTH DB
    Database: tdmu_auth_db
    Chứa dữ liệu xác thực, vai trò, quyền hạn, tài khoản.
*/

IF DB_ID(N'tdmu_auth_db') IS NULL
BEGIN
    CREATE DATABASE tdmu_auth_db;
END
GO

USE tdmu_auth_db;
GO

IF OBJECT_ID(N'dbo.vai_tro_quyen_han', N'U') IS NOT NULL DROP TABLE dbo.vai_tro_quyen_han;
IF OBJECT_ID(N'dbo.nguoi_dung', N'U') IS NOT NULL DROP TABLE dbo.nguoi_dung;
IF OBJECT_ID(N'dbo.quyen_han', N'U') IS NOT NULL DROP TABLE dbo.quyen_han;
IF OBJECT_ID(N'dbo.vai_tro', N'U') IS NOT NULL DROP TABLE dbo.vai_tro;
GO

CREATE TABLE dbo.vai_tro (
    id_vai_tro              INT IDENTITY(1,1) PRIMARY KEY,
    ma_vai_tro              NVARCHAR(50)  NOT NULL,
    ten_vai_tro             NVARCHAR(100) NOT NULL,
    mo_ta                   NVARCHAR(500) NULL,
    la_vai_tro_he_thong     BIT NOT NULL DEFAULT 1,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_vai_tro_ma_vai_tro UNIQUE (ma_vai_tro)
);
GO

CREATE TABLE dbo.quyen_han (
    id_quyen_han            INT IDENTITY(1,1) PRIMARY KEY,
    ma_quyen_han            NVARCHAR(100) NOT NULL,
    ten_quyen_han           NVARCHAR(200) NOT NULL,
    ma_phan_he              NVARCHAR(50)  NOT NULL,
    mo_ta                   NVARCHAR(500) NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_quyen_han_ma_quyen_han UNIQUE (ma_quyen_han)
);
GO

CREATE TABLE dbo.nguoi_dung (
    id_nguoi_dung           BIGINT IDENTITY(1,1) PRIMARY KEY,
    id_sso_ben_ngoai        NVARCHAR(200) NULL,
    ten_dang_nhap           NVARCHAR(100) NULL,
    ho_ten                  NVARCHAR(200) NULL,
    dia_chi_email           NVARCHAR(200) NULL,
    so_dien_thoai           NVARCHAR(30)  NULL,
    mat_khau_hash           NVARCHAR(512) NULL,
    mat_khau_salt           NVARCHAR(128) NULL,
    token_dat_lai_mat_khau  NVARCHAR(200) NULL,
    token_dat_lai_het_han   DATETIME2 NULL,
    id_don_vi_tu_content    BIGINT NULL,
    id_vai_tro              INT NOT NULL,
    dang_hoat_dong          BIT NOT NULL DEFAULT 1,
    lan_dang_nhap_cuoi      DATETIME2 NULL,
    ngay_tao                DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ngay_cap_nhat           DATETIME2 NULL,
    CONSTRAINT FK_nguoi_dung_vai_tro FOREIGN KEY (id_vai_tro) REFERENCES dbo.vai_tro(id_vai_tro)
);
GO

CREATE TABLE dbo.vai_tro_quyen_han (
    id_vai_tro              INT NOT NULL,
    id_quyen_han            INT NOT NULL,
    ngay_cap_quyen          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    PRIMARY KEY (id_vai_tro, id_quyen_han),
    CONSTRAINT FK_vai_tro_quyen_han_vai_tro FOREIGN KEY (id_vai_tro) REFERENCES dbo.vai_tro(id_vai_tro),
    CONSTRAINT FK_vai_tro_quyen_han_quyen_han FOREIGN KEY (id_quyen_han) REFERENCES dbo.quyen_han(id_quyen_han)
);
GO

CREATE INDEX IX_nguoi_dung_id_vai_tro ON dbo.nguoi_dung(id_vai_tro);
CREATE INDEX IX_nguoi_dung_ten_dang_nhap ON dbo.nguoi_dung(ten_dang_nhap);
CREATE INDEX IX_nguoi_dung_email ON dbo.nguoi_dung(dia_chi_email);
CREATE INDEX IX_nguoi_dung_id_don_vi_tu_content ON dbo.nguoi_dung(id_don_vi_tu_content);
GO

INSERT INTO dbo.vai_tro (ma_vai_tro, ten_vai_tro, mo_ta) VALUES
(N'GUEST',   N'Khách',               N'Truy cập chế độ khách, xem thông tin công khai, tìm đường cơ bản'),
(N'STUDENT', N'Sinh viên',           N'Tra cứu phòng học, hỏi thủ tục, tạo yêu cầu hỗ trợ'),
(N'STAFF',   N'Cán bộ / Giảng viên', N'Tra phòng dạy và thông tin chức năng'),
(N'ADMIN',   N'Quản trị viên',       N'Quản lý nội dung, FAQ, POI, ticket, phân quyền, bản đồ');
GO

INSERT INTO dbo.quyen_han (ma_quyen_han, ten_quyen_han, ma_phan_he, mo_ta) VALUES
(N'CONTENT_VIEW_PUBLIC',   N'Xem noi dung cong khai',          N'CONTENT', N'Cho trang cong khai va guest mode'),
(N'CONTENT_MANAGE',        N'Quản lý nội dung hệ thống',       N'CONTENT', N'Thêm, sửa, duyệt, ẩn hiện nội dung'),
(N'FAQ_MANAGE',            N'Quan ly FAQ',                     N'FAQ',     N'Them, sua, xoa cau hoi thuong gap'),
(N'PROCEDURE_MANAGE',      N'Quan ly thu tuc',                 N'PROC',    N'Quan ly quy trinh va ho so can chuan bi'),
(N'MAP_VIEW',              N'Xem ban do va tuyen duong',       N'MAP',     N'Tra cuu phong, tim duong trong truong'),
(N'MAP_MANAGE',            N'Quan ly ban do va loi di',        N'MAP',     N'Cap nhat point, polygon, edge, POI'),
(N'POI_MANAGE',            N'Quan ly POI',                     N'MAP',     N'Quan ly diem quan tam trong truong'),
(N'TICKET_CREATE',         N'Tạo ticket hỗ trợ',               N'TICKET',  N'Tạo yêu cầu hỗ trợ từ giao diện'),
(N'TICKET_MANAGE',         N'Quan ly ticket ho tro',           N'TICKET',  N'Phan cong va xu ly ticket'),
(N'ROOM_SCHEDULE_VIEW',    N'Xem lich phong hoc va phong day', N'ROOM',    N'Tra cuu phong theo mon hoc va ngay hoc'),
(N'ACCESS_CONTROL_MANAGE', N'Quản lý phân quyền',              N'AUTH',    N'Gán quyền theo vai trò, khóa mở tài khoản');
GO

INSERT INTO dbo.vai_tro_quyen_han (id_vai_tro, id_quyen_han)
SELECT r.id_vai_tro, p.id_quyen_han
FROM dbo.vai_tro r
JOIN dbo.quyen_han p ON 1 = 1
WHERE (r.ma_vai_tro = N'GUEST'   AND p.ma_quyen_han IN (N'CONTENT_VIEW_PUBLIC', N'MAP_VIEW'))
   OR (r.ma_vai_tro = N'STUDENT' AND p.ma_quyen_han IN (N'CONTENT_VIEW_PUBLIC', N'MAP_VIEW', N'TICKET_CREATE', N'ROOM_SCHEDULE_VIEW'))
   OR (r.ma_vai_tro = N'STAFF'   AND p.ma_quyen_han IN (N'CONTENT_VIEW_PUBLIC', N'MAP_VIEW', N'ROOM_SCHEDULE_VIEW', N'TICKET_CREATE'))
   OR (r.ma_vai_tro = N'ADMIN'   AND p.ma_quyen_han IN (N'CONTENT_VIEW_PUBLIC', N'CONTENT_MANAGE', N'FAQ_MANAGE', N'PROCEDURE_MANAGE', N'MAP_VIEW', N'MAP_MANAGE', N'POI_MANAGE', N'TICKET_MANAGE', N'ROOM_SCHEDULE_VIEW', N'ACCESS_CONTROL_MANAGE'));
GO
