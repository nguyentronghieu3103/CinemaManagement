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

IF COL_LENGTH(N'dbo.WebVnpayPayments', N'BookingPoints') IS NULL
BEGIN
    ALTER TABLE dbo.WebVnpayPayments ADD
        BookingPoints bigint NOT NULL CONSTRAINT DF_WebVnpayPayments_BookingPoints DEFAULT (0) CHECK (BookingPoints >= 0),
        BookingVoucherCode varchar(32) NULL,
        BookingMemberRewardId int NULL REFERENCES dbo.MemberRewards(MemberRewardId);

    EXEC(N'UPDATE p SET BookingPoints = ISNULL(TRY_CONVERT(bigint, JSON_VALUE(p.QuoteJson, ''$.Points'')), 0),
            BookingVoucherCode = JSON_VALUE(p.QuoteJson, ''$.Voucher''),
            BookingMemberRewardId = TRY_CONVERT(int, JSON_VALUE(p.QuoteJson, ''$.MemberRewardId''))
        FROM dbo.WebVnpayPayments p
        WHERE p.Purpose = ''Booking'' AND p.State = ''Waiting'' AND p.ExpiresAtUtc > SYSUTCDATETIME()
          AND ISJSON(p.QuoteJson) = 1;');

    -- Reopen only the approvals expired by the old deadline with no conflicting refund, check-in or delivery.
    ;WITH OldApprovals AS
    (
        SELECT r.RefundRequestId, ROW_NUMBER() OVER(PARTITION BY r.OrderId ORDER BY r.RefundRequestId DESC) AS Rank
        FROM dbo.RefundRequests r
        JOIN dbo.Orders o ON o.OrderId = r.OrderId
        JOIN dbo.Showtimes s ON s.ShowtimeId = o.ShowtimeId
        WHERE r.Status = 'Expired' AND r.IsDisruption = 0 AND r.ApprovedOrRejectedByUserId IS NOT NULL
          AND o.Status = 'Paid' AND o.PaymentNeedsReview = 0 AND s.SalesStatus <> 'Cancelled'
          AND NOT EXISTS (SELECT 1 FROM dbo.RefundRequests currentRequest WHERE currentRequest.OrderId = r.OrderId
              AND (currentRequest.Status IN ('Pending', 'Approved', 'Refunded') OR currentRequest.RefundRequestId > r.RefundRequestId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Tickets t WHERE t.OrderId = o.OrderId
              AND (t.CheckedInAtUtc IS NOT NULL OR t.CancelledAtUtc IS NOT NULL))
          AND NOT EXISTS (SELECT 1 FROM dbo.OrderProducts line WHERE line.OrderId = o.OrderId AND line.FulfilledAtUtc IS NOT NULL)
    )
    UPDATE r SET Status = 'Approved'
    FROM dbo.RefundRequests r JOIN OldApprovals old ON old.RefundRequestId = r.RefundRequestId
    WHERE old.Rank = 1;
END;

EXEC sys.sp_executesql N'
CREATE OR ALTER TRIGGER dbo.TR_PointTransactions_UpdateBalances ON dbo.PointTransactions
AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51101, N''Sổ điểm chỉ được thêm dòng. Hãy dùng giao dịch đảo hoặc điều chỉnh.'', 1;

    DECLARE @ReversedOrders TABLE (OrderId int PRIMARY KEY);
    INSERT @ReversedOrders(OrderId)
    SELECT o.OrderId FROM dbo.Orders AS o WITH (UPDLOCK, HOLDLOCK)
    WHERE EXISTS (SELECT 1 FROM inserted AS i WHERE i.OrderId = o.OrderId AND i.EntryType IN (''Reverse'', ''Restore''))
      AND (o.Status = ''Refunded'' OR (o.PaymentNeedsReview = 1 AND EXISTS
        (SELECT 1 FROM dbo.AuditLogs AS log WHERE log.EntityType = ''Order'' AND log.ActionCode = ''LegacyPaymentRejected''
          AND log.EntityKey = CONVERT(varchar(20), o.OrderId))));

    IF EXISTS
    (
        SELECT 1 FROM inserted AS i
        LEFT JOIN dbo.Orders AS o WITH (UPDLOCK, HOLDLOCK) ON o.OrderId = i.OrderId
        LEFT JOIN dbo.PointTransactions AS src ON src.PointTransactionId = i.SourcePointTransactionId
        LEFT JOIN @ReversedOrders AS reversed ON reversed.OrderId = i.OrderId
        WHERE (i.EntryType = ''Earn'' AND (o.Status <> ''Paid'' OR o.PaymentNeedsReview = 1))
           OR (i.EntryType = ''Reverse'' AND (reversed.OrderId IS NULL OR i.OrderId <> src.OrderId))
    )
        THROW 51102, N''Chỉ tích điểm cho đơn đủ điều kiện và đảo điểm khi đã hoàn tiền hoặc xác nhận chưa thu.'', 1;

    IF EXISTS
    (
        SELECT 1 FROM inserted AS i
        JOIN dbo.PointTransactions AS src ON src.PointTransactionId = i.SourcePointTransactionId
        LEFT JOIN dbo.MemberRewards AS r WITH (UPDLOCK, HOLDLOCK) ON r.SourcePointTransactionId = i.SourcePointTransactionId
        LEFT JOIN @ReversedOrders AS reversed ON reversed.OrderId = i.OrderId
        WHERE i.EntryType = ''Restore'' AND
        (
            (r.MemberRewardId IS NOT NULL AND (r.Status NOT IN (''Expired'', ''Revoked'') OR EXISTS
                (SELECT 1 FROM dbo.Tickets AS t WITH (UPDLOCK, HOLDLOCK)
                 WHERE t.MemberRewardId = r.MemberRewardId AND t.CancelledAtUtc IS NULL
                   AND (reversed.OrderId IS NULL OR t.OrderId <> reversed.OrderId))))
            OR (r.MemberRewardId IS NULL AND (reversed.OrderId IS NULL OR reversed.OrderId <> src.OrderId))
        )
    )
        THROW 51103, N''Chỉ trả điểm khi đơn đã xử lý hoặc quyền đã hết hạn hay thu hồi.'', 1;

    -- Honor the exact point reservation of an already paid Web order even if an earlier sale was refunded in the meantime.
    IF EXISTS
    (
        SELECT 1 FROM inserted AS i
        JOIN dbo.Members AS m WITH (UPDLOCK, HOLDLOCK) ON m.MemberId = i.MemberId
        WHERE i.EntryType IN (''Redeem'', ''Adjust'') AND NOT (i.EntryType = ''Redeem'' AND EXISTS
            (SELECT 1 FROM dbo.WebVnpayPayments AS p JOIN dbo.Orders AS o ON o.OrderId = p.OrderId
             WHERE p.OrderId = i.OrderId AND o.MemberId = i.MemberId AND o.Status = ''Paid'' AND o.PaidAtUtc <= p.ExpiresAtUtc
               AND p.Purpose = ''Booking'' AND p.State = ''Paid'' AND p.BookingPoints = -i.SpendablePointsDelta
               AND NOT EXISTS (SELECT 1 FROM dbo.PointTransactions prior WHERE prior.OrderId = i.OrderId
                   AND prior.EntryType = ''Redeem'' AND prior.PointTransactionId <> i.PointTransactionId)))
        GROUP BY m.MemberId, m.TierPoints, m.SpendablePoints
        HAVING SUM(i.TierPointsDelta) < 0 AND m.TierPoints + SUM(i.TierPointsDelta) < 0
            OR SUM(i.SpendablePointsDelta) < 0 AND m.SpendablePoints + SUM(i.SpendablePointsDelta) < 0
    )
        THROW 51113, N''Số dư điểm khả dụng không đủ.'', 1;

    ;WITH Deltas AS
    (
        SELECT MemberId, SUM(TierPointsDelta) AS TierDelta, SUM(SpendablePointsDelta) AS SpendableDelta
        FROM inserted GROUP BY MemberId
    )
    UPDATE m
    SET TierPoints = m.TierPoints + d.TierDelta,
        SpendablePoints = m.SpendablePoints + d.SpendableDelta
    FROM dbo.Members AS m JOIN Deltas AS d ON d.MemberId = m.MemberId;
END;';

IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 0 AND name = N'CinemaSchemaVersion')
    EXEC sys.sp_addextendedproperty @name = N'CinemaSchemaVersion', @value = 16;

COMMIT TRANSACTION;
