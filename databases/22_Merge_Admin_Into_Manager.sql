/*
  GỘP VAI TRÒ ADMIN VÀO QUẢN LÝ · CinemaManagement · schema 22
  Chạy một lần trên dữ liệu có sẵn, sau khi đã sao lưu và trước khi dùng bản ứng dụng đã bỏ vai trò Admin.
  - Mọi tài khoản Admin chuyển thành Quản lý: giữ tên đăng nhập, mật khẩu và lịch sử; phiên cũ phải đăng nhập lại.
  - Bỏ các dòng phân quyền của Admin và Quản lý, vì Quản lý luôn có toàn quyền. Quyền của Nhân viên giữ nguyên.
  - Hai ràng buộc CHECK không còn nhận vai trò Admin.
  Chạy lại nhiều lần vẫn an toàn.
*/
USE [CinemaManagement];
GO
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @locked int;
EXEC @locked = sys.sp_getapplock @Resource = N'Cinema.MergeAdminIntoManager', @LockMode = 'Exclusive',
    @LockOwner = 'Transaction', @LockTimeout = 30000;
IF @locked < 0 THROW 51222, N'Không lấy được khóa gộp vai trò.', 1;

DECLARE @names nvarchar(max) =
    (SELECT STRING_AGG(CAST(LoginName AS nvarchar(max)), N', ') WITHIN GROUP (ORDER BY LoginName)
     FROM dbo.UserAccounts WITH (UPDLOCK, HOLDLOCK) WHERE RoleCode = 'Admin');

UPDATE dbo.UserAccounts
SET RoleCode = 'Manager', CredentialVersion = CredentialVersion + 1
WHERE RoleCode = 'Admin';

IF @names IS NOT NULL
    INSERT dbo.AuditLogs (ActionCode, EntityType, EntityKey, DetailsJson)
    VALUES ('AdminRoleMerged', 'Role', N'Admin',
        (SELECT N'Chuyển thành Quản lý: ' + @names AS note FOR JSON PATH, WITHOUT_ARRAY_WRAPPER));

DELETE dbo.RolePermissions WHERE RoleCode IN ('Admin', 'Manager');

ALTER TABLE dbo.UserAccounts DROP CONSTRAINT IF EXISTS CK_UserAccounts_Role;
ALTER TABLE dbo.UserAccounts WITH CHECK ADD CONSTRAINT CK_UserAccounts_Role
    CHECK (RoleCode IN ('Manager','Employee','Customer'));

ALTER TABLE dbo.RolePermissions DROP CONSTRAINT IF EXISTS CK_RolePermissions_Values;
ALTER TABLE dbo.RolePermissions WITH CHECK ADD CONSTRAINT CK_RolePermissions_Values CHECK
(
    RoleCode = 'Employee'
    AND LEN(FeatureCode) > 0
    AND ActionCode IN ('View','Create','Edit','Delete','Approve','Reject','Confirm','Export','Print')
);
COMMIT TRANSACTION;

-- Kết quả: số tài khoản theo vai trò.
SELECT RoleCode, COUNT(*) AS Accounts, SUM(CAST(IsActive AS int)) AS Active
FROM dbo.UserAccounts
GROUP BY RoleCode
ORDER BY RoleCode;
