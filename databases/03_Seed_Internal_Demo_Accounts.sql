-- Các mật khẩu mẫu được lưu dưới dạng hash của ASP.NET Core PasswordHasher.
-- Tài khoản trùng tên được giữ nguyên khi chạy lại script.
USE [CinemaManagement];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_NAME() <> N'CinemaManagement' OR OBJECT_ID(N'dbo.UserAccounts', N'U') IS NULL
    THROW 51002, N'Hãy chạy script 01 và 02 trên database CinemaManagement trước.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.UserAccounts
        (LoginName, DisplayName, PasswordHash, RoleCode, IsActive, MustChangePassword)
    SELECT demo.LoginName, demo.DisplayName, demo.PasswordHash, demo.RoleCode, 1, 0
    FROM (VALUES
        (N'staff1', N'Nhân viên mẫu', N'AQAAAAIAAYagAAAAEIMShxQAEMiDbIODT4TDb92w4mJjXjfhbNa7wRL0cSLeKAxlzAUzj/ftCB/GyRMcDA==', 'Employee'),
        (N'management', N'Quản lý mẫu', N'AQAAAAIAAYagAAAAEH/BiWaHU3nnzjf1PC17LB1fPWFSGfJxqiEQQRaoz3Q3D5edK3M+X4aO06Q3j8nwZQ==', 'Manager'),
        (N'admin', N'Quản trị viên mẫu', N'AQAAAAIAAYagAAAAEMp+zk3SoGFvDlIoWLggtRcPYTxwYqockB42PCvljeykL7u22iIeYbcFH9hnRz0zsA==', 'Admin')
    ) AS demo (LoginName, DisplayName, PasswordHash, RoleCode)
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.UserAccounts AS existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.LoginName = demo.LoginName
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
