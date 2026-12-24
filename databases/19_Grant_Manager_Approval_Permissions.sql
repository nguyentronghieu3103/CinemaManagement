/*
  CẤP HAI QUYỀN DUYỆT CHO QUẢN LÝ · CinemaManagement · schema 17
  Thêm "Duyệt hoàn tiền" và "Duyệt ca" (gồm đóng ca hộ) cho vai trò Quản lý trên dữ liệu có sẵn.
  Mỗi database chỉ cấp một lần. Chạy lại không bật lại quyền mà Admin đã tắt.
  Web cũng tự chạy phần này khi khởi động và sau khi phục hồi bản sao lưu cũ.
  Database mới chưa phân quyền Quản lý thì script bỏ qua, Web sẽ cấp đủ bộ mặc định khi khởi động.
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

-- Kết quả: quyền duyệt hiện có của Quản lý.
SELECT FeatureCode, ActionCode, UpdatedAtUtc
FROM dbo.RolePermissions
WHERE RoleCode = 'Manager' AND FeatureCode IN ('refunds', 'shifts')
ORDER BY FeatureCode, ActionCode;
