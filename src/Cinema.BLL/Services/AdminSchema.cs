namespace Cinema.BLL.Services;

/// <summary>
/// Các bảng bổ sung cho Admin/Quản lý: nhà phát hành, ca làm mẫu, quầy bán,
/// và quyền duyệt của Quản lý. Câu lệnh chạy lại nhiều lần vẫn an toàn;
/// phần tạo bảng giống databases/13_Add_Distributors_ShiftTemplates_PosTerminals.sql.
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

    /// <summary>
    /// Cấp quyền "Duyệt hoàn tiền" và "Duyệt ca" cho vai trò Quản lý, đúng một lần cho mỗi cơ sở dữ liệu.
    /// Dòng nhật ký ManagerApprovalsGranted đánh dấu đã cấp, nên quyền Admin đã tắt không bị bật lại.
    /// Nội dung giống databases/19_Grant_Manager_Approval_Permissions.sql.
    /// </summary>
    public const string GrantManagerApprovalsSql = """
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        DECLARE @locked int;
        EXEC @locked = sys.sp_getapplock @Resource = N'Cinema.GrantManagerApprovals', @LockMode = 'Exclusive',
            @LockOwner = 'Transaction', @LockTimeout = 30000;
        IF @locked < 0 THROW 51219, N'Không lấy được khóa cấp quyền duyệt.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AuditLogs WHERE ActionCode = 'ManagerApprovalsGranted'
                       AND EntityType = 'Role' AND EntityKey = N'Manager')
           AND (EXISTS (SELECT 1 FROM dbo.RolePermissions WHERE RoleCode = 'Manager')
                OR EXISTS (SELECT 1 FROM dbo.AuditLogs WHERE ActionCode = 'PermissionsUpdated'
                           AND EntityType = 'Role' AND EntityKey = N'Manager'))
        BEGIN
            INSERT dbo.RolePermissions (RoleCode, FeatureCode, ActionCode)
            SELECT 'Manager', g.FeatureCode, g.ActionCode
            FROM (VALUES ('refunds', 'View'), ('refunds', 'Approve'), ('shifts', 'View'), ('shifts', 'Approve'))
                 AS g (FeatureCode, ActionCode)
            WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePermissions AS p WHERE p.RoleCode = 'Manager'
                              AND p.FeatureCode = g.FeatureCode AND p.ActionCode = g.ActionCode);
            INSERT dbo.AuditLogs (ActionCode, EntityType, EntityKey)
            VALUES ('ManagerApprovalsGranted', 'Role', N'Manager');
        END;
        COMMIT TRANSACTION;
        """;
}
