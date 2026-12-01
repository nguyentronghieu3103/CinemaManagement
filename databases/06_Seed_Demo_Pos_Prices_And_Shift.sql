-- Giá và ca dùng để kiểm thử bước chọn ghế POS sau khi chạy 03 và 04.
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

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @LockResult int;
    EXEC @LockResult = sys.sp_getapplock @Resource = N'CinemaManagement.DemoPos.PricesAndShift',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @LockResult < 0 THROW 51020, N'Không thể khóa dữ liệu mẫu POS.', 1;

    DECLARE @EmployeeId int = (SELECT UserAccountId FROM dbo.UserAccounts
        WHERE LoginName = N'staff1' AND RoleCode = 'Employee' AND IsActive = 1);
    IF @EmployeeId IS NULL THROW 51021, N'Cần tài khoản nhân viên mẫu staff1 đang hoạt động.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Showtimes AS s JOIN dbo.Movies AS m ON m.MovieId = s.MovieId
        WHERE m.ContractNumber LIKE N'DEMO-POS-NOVDEC26-%' AND m.DistributorName = N'Storyline Demo')
        THROW 51022, N'Hãy chạy script lịch chiếu mẫu 04 trước.', 1;

    INSERT dbo.TicketPriceRules (ShowtimeId, RuleName, RuleType, SeatType, FormatCode, Amount)
    SELECT s.ShowtimeId, pricePlan.Name, pricePlan.RuleType, pricePlan.SeatType, pricePlan.FormatCode, pricePlan.Amount
    FROM dbo.Showtimes AS s
    JOIN dbo.Movies AS m ON m.MovieId = s.MovieId
    CROSS JOIN (VALUES
        (N'DEMO POS - Ghế thường', 'Base', 'Standard', NULL, 70000),
        (N'DEMO POS - Ghế VIP', 'Base', 'VIP', NULL, 90000),
        (N'DEMO POS - Ghế đôi', 'Base', 'Sweetbox', NULL, 150000),
        (N'DEMO POS - Phụ thu 3D', 'Surcharge', NULL, '3D', 20000)
    ) AS pricePlan (Name, RuleType, SeatType, FormatCode, Amount)
    WHERE m.ContractNumber LIKE N'DEMO-POS-NOVDEC26-%' AND m.DistributorName = N'Storyline Demo'
      AND (pricePlan.FormatCode IS NULL OR s.FormatCode = pricePlan.FormatCode)
      AND NOT EXISTS (SELECT 1 FROM dbo.TicketPriceRules AS existing
          WHERE existing.ShowtimeId = s.ShowtimeId AND existing.RuleName = pricePlan.Name);

    IF NOT EXISTS (SELECT 1 FROM dbo.Shifts WITH (UPDLOCK, HOLDLOCK)
        WHERE EmployeeUserId = @EmployeeId AND Status = 'Open')
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Shifts WITH (UPDLOCK, HOLDLOCK)
            WHERE TerminalCode = 'POS-DEMO-STAFF1' AND Status = 'Open')
            THROW 51023, N'Máy POS-DEMO-STAFF1 đã được dùng trong một ca khác.', 1;

        INSERT dbo.Shifts (ShiftCode, EmployeeUserId, TerminalCode, WorkDateLocal, ShiftLabel, OpeningCash, OpeningNote)
        VALUES (CONCAT('DEMO-', LEFT(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), 27)),
            @EmployeeId, 'POS-DEMO-STAFF1', CONVERT(date, DATEADD(hour, 7, SYSUTCDATETIME())),
            N'Ca POS thử nghiệm', 0, N'Dữ liệu mẫu cho bước chọn ghế.');
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
