/*
    13. Bảng bổ sung cho Admin / Quản lý:
        - Distributors   : nhà phát hành (Movies.DistributorName vẫn lưu tên, khớp theo Name)
        - ShiftTemplates : ca làm mẫu do Quản lý tạo, Nhân viên chọn khi mở ca
        - PosTerminals   : quầy bán do Quản lý tạo, Nhân viên chọn khi mở ca
    Chạy lại nhiều lần vẫn an toàn. Server Cinema.Web cũng tự tạo các bảng này khi khởi động.
*/
USE CinemaManagement;
GO

IF OBJECT_ID(N'dbo.Distributors', N'U') IS NULL
CREATE TABLE dbo.Distributors
(
    DistributorId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Distributors PRIMARY KEY,
    Name nvarchar(160) NOT NULL CONSTRAINT UQ_Distributors_Name UNIQUE,
    ContactName nvarchar(120) NULL,
    Phone varchar(20) NULL,
    Email nvarchar(254) NULL,
    Note nvarchar(500) NULL,
    CreatedAtUtc datetime2(0) NOT NULL CONSTRAINT DF_Distributors_Created DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_Distributors_Name CHECK (LEN(Name) > 0)
);
GO

IF OBJECT_ID(N'dbo.ShiftTemplates', N'U') IS NULL
CREATE TABLE dbo.ShiftTemplates
(
    ShiftTemplateId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ShiftTemplates PRIMARY KEY,
    Label nvarchar(50) NOT NULL CONSTRAINT UQ_ShiftTemplates_Label UNIQUE,
    StartLocal time(0) NOT NULL,
    EndLocal time(0) NOT NULL,
    IsActive bit NOT NULL CONSTRAINT DF_ShiftTemplates_Active DEFAULT (1),
    CONSTRAINT CK_ShiftTemplates_Values CHECK (LEN(Label) > 0 AND StartLocal <> EndLocal)
);
GO

IF OBJECT_ID(N'dbo.PosTerminals', N'U') IS NULL
CREATE TABLE dbo.PosTerminals
(
    PosTerminalId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosTerminals PRIMARY KEY,
    TerminalCode varchar(24) NOT NULL CONSTRAINT UQ_PosTerminals_Code UNIQUE,
    TerminalName nvarchar(80) NOT NULL,
    IsActive bit NOT NULL CONSTRAINT DF_PosTerminals_Active DEFAULT (1),
    CONSTRAINT CK_PosTerminals_Values CHECK (LEN(TerminalCode) > 0 AND LEN(TerminalName) > 0)
);
GO

/* Dữ liệu mẫu để Nhân viên chọn khi mở ca. */
IF NOT EXISTS (SELECT 1 FROM dbo.ShiftTemplates)
    INSERT dbo.ShiftTemplates (Label, StartLocal, EndLocal)
    VALUES (N'Ca sáng', '08:00', '14:00'), (N'Ca chiều', '14:00', '20:00'), (N'Ca tối', '20:00', '02:00');
IF NOT EXISTS (SELECT 1 FROM dbo.PosTerminals)
    INSERT dbo.PosTerminals (TerminalCode, TerminalName)
    VALUES ('QUAY-01', N'Quầy vé 1'), ('QUAY-02', N'Quầy vé 2'), ('QUAY-BAP', N'Quầy bắp nước');
GO
