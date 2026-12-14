namespace Cinema.BLL.Services;

/// <summary>
/// Các bảng bổ sung cho Admin/Quản lý: nhà phát hành, ca làm mẫu, quầy bán. Câu lệnh chạy lại nhiều lần vẫn an toàn;
/// nội dung giống databases/13_Add_Distributors_ShiftTemplates_PosTerminals.sql.
/// </summary>
public static class AdminSchema
{
    public const string EnsureTablesSql = """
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

        IF OBJECT_ID(N'dbo.ShiftTemplates', N'U') IS NULL
        BEGIN
        CREATE TABLE dbo.ShiftTemplates
        (
            ShiftTemplateId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ShiftTemplates PRIMARY KEY,
            Label nvarchar(50) NOT NULL CONSTRAINT UQ_ShiftTemplates_Label UNIQUE,
            StartLocal time(0) NOT NULL,
            EndLocal time(0) NOT NULL,
            IsActive bit NOT NULL CONSTRAINT DF_ShiftTemplates_Active DEFAULT (1),
            CONSTRAINT CK_ShiftTemplates_Values CHECK (LEN(Label) > 0 AND StartLocal <> EndLocal)
        );
        INSERT dbo.ShiftTemplates (Label, StartLocal, EndLocal)
        VALUES (N'Ca sáng', '08:00', '14:00'), (N'Ca chiều', '14:00', '20:00'), (N'Ca tối', '20:00', '02:00');
        END;

        IF OBJECT_ID(N'dbo.PosTerminals', N'U') IS NULL
        BEGIN
        CREATE TABLE dbo.PosTerminals
        (
            PosTerminalId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PosTerminals PRIMARY KEY,
            TerminalCode varchar(24) NOT NULL CONSTRAINT UQ_PosTerminals_Code UNIQUE,
            TerminalName nvarchar(80) NOT NULL,
            IsActive bit NOT NULL CONSTRAINT DF_PosTerminals_Active DEFAULT (1),
            CONSTRAINT CK_PosTerminals_Values CHECK (LEN(TerminalCode) > 0 AND LEN(TerminalName) > 0)
        );
        INSERT dbo.PosTerminals (TerminalCode, TerminalName)
        VALUES ('QUAY-01', N'Quầy vé 1'), ('QUAY-02', N'Quầy vé 2'), ('QUAY-BAP', N'Quầy bắp nước');
        END;
        """;
}
