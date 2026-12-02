USE [CinemaManagement];
GO

SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;

ALTER TABLE dbo.RefundRequests DROP CONSTRAINT CK_RefundRequests_Payout;
ALTER TABLE dbo.RefundRequests WITH CHECK ADD CONSTRAINT CK_RefundRequests_Payout CHECK
(
    (Status IN ('Pending', 'Approved', 'Rejected') AND ProcessedByUserId IS NULL AND ProcessedAtUtc IS NULL
        AND RefundMethod IS NULL AND BankRefundReference IS NULL AND CashRefundShiftId IS NULL)
    OR (Status = 'Refunded' AND ProcessedByUserId IS NOT NULL AND ProcessedAtUtc IS NOT NULL
        AND ProcessedAtUtc >= ReviewedAtUtc AND
        (
            (PaidOrderAmount = RefundFee AND RefundMethod IS NULL
                AND BankRefundReference IS NULL AND CashRefundShiftId IS NULL)
            OR (PaidOrderAmount > RefundFee AND RefundMethod IS NOT NULL AND
                (
                    (RefundMethod = 'Cash' AND CashRefundShiftId IS NOT NULL AND BankRefundReference IS NULL)
                    OR (RefundMethod IN ('VietQR', 'VNPAY') AND CashRefundShiftId IS NULL
                        AND BankRefundReference IS NOT NULL AND LEN(BankRefundReference) > 0)
                ))
        ))
);

ALTER TABLE dbo.TicketScanLogs DROP CONSTRAINT CK_TicketScanLogs_Result;
ALTER TABLE dbo.TicketScanLogs WITH CHECK ADD CONSTRAINT CK_TicketScanLogs_Result CHECK
(
    LEN(ScanInput) > 0 AND
    (
        (ResultCode = 'NotFound' AND TicketId IS NULL)
        OR (ResultCode IN ('Valid', 'Admitted', 'AlreadyUsed', 'WrongShowtime', 'NotInWindow', 'Cancelled', 'RefundHeld')
            AND TicketId IS NOT NULL)
    )
);

-- A reversal can exceed the remaining points if an earlier purchase's points have already been used.
-- The ledger keeps that debt and future earns offset it. Redemption still requires sufficient points.
IF OBJECT_ID(N'dbo.CK_Members_Points', N'C') IS NOT NULL
    ALTER TABLE dbo.Members DROP CONSTRAINT CK_Members_Points;

EXEC sys.sp_executesql N'
CREATE OR ALTER TRIGGER dbo.TR_PointTransactions_UpdateBalances ON dbo.PointTransactions
AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51101, N''Sổ điểm chỉ được thêm dòng. Hãy dùng giao dịch đảo hoặc điều chỉnh.'', 1;

    IF EXISTS
    (
        SELECT 1
        FROM inserted AS i
        LEFT JOIN dbo.Orders AS o WITH (UPDLOCK, HOLDLOCK) ON o.OrderId = i.OrderId
        LEFT JOIN dbo.PointTransactions AS src ON src.PointTransactionId = i.SourcePointTransactionId
        WHERE (i.EntryType = ''Earn'' AND o.Status <> ''Paid'')
            OR (i.EntryType = ''Reverse'' AND (o.Status <> ''Refunded'' OR i.OrderId <> src.OrderId))
    )
        THROW 51102, N''Chỉ tích điểm cho đơn đã thanh toán và đảo điểm gốc của đúng đơn đã hoàn.'', 1;

    IF EXISTS
    (
        SELECT 1
        FROM inserted AS i
        JOIN dbo.PointTransactions AS src ON src.PointTransactionId = i.SourcePointTransactionId
        LEFT JOIN dbo.MemberRewards AS r WITH (UPDLOCK, HOLDLOCK)
            ON r.SourcePointTransactionId = i.SourcePointTransactionId
        WHERE i.EntryType = ''Restore'' AND
        (
            (r.MemberRewardId IS NOT NULL AND
                (r.Status NOT IN (''Expired'', ''Revoked'') OR EXISTS
                    (SELECT 1 FROM dbo.Tickets AS t WITH (UPDLOCK, HOLDLOCK)
                     WHERE t.MemberRewardId = r.MemberRewardId AND t.CancelledAtUtc IS NULL)))
            OR (r.MemberRewardId IS NULL AND NOT EXISTS
                (SELECT 1 FROM dbo.Orders AS o WITH (UPDLOCK, HOLDLOCK)
                 WHERE o.OrderId = i.OrderId AND o.OrderId = src.OrderId AND o.Status = ''Refunded''
                   AND NOT EXISTS (SELECT 1 FROM dbo.Tickets AS t WITH (UPDLOCK, HOLDLOCK)
                                   WHERE t.OrderId = o.OrderId AND t.CancelledAtUtc IS NULL)))
        )
    )
        THROW 51103, N''Chỉ trả điểm cho đơn đã hoàn hoặc quyền đã hết hạn hay thu hồi, khi không còn vé hiệu lực.'', 1;

    IF EXISTS
    (
        SELECT 1
        FROM inserted AS i
        JOIN dbo.Members AS m WITH (UPDLOCK, HOLDLOCK) ON m.MemberId = i.MemberId
        WHERE i.EntryType IN (''Redeem'', ''Adjust'')
        GROUP BY m.MemberId, m.TierPoints, m.SpendablePoints
        HAVING SUM(i.TierPointsDelta) < 0 AND m.TierPoints + SUM(i.TierPointsDelta) < 0
            OR SUM(i.SpendablePointsDelta) < 0 AND m.SpendablePoints + SUM(i.SpendablePointsDelta) < 0
    )
        THROW 51113, N''Số dư điểm khả dụng không đủ.'', 1;

    ;WITH Deltas AS
    (
        SELECT MemberId, SUM(TierPointsDelta) AS TierDelta, SUM(SpendablePointsDelta) AS SpendableDelta
        FROM inserted
        GROUP BY MemberId
    )
    UPDATE m
    SET TierPoints = m.TierPoints + d.TierDelta,
        SpendablePoints = m.SpendablePoints + d.SpendableDelta
    FROM dbo.Members AS m
    JOIN Deltas AS d ON d.MemberId = m.MemberId;
END;';

COMMIT;
GO
