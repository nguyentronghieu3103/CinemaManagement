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

IF OBJECT_ID(N'dbo.WebStockReservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WebStockReservations
    (
        AttemptId uniqueidentifier NOT NULL REFERENCES dbo.WebVnpayPayments(AttemptId),
        ProductId int NOT NULL REFERENCES dbo.Products(ProductId),
        Quantity int NOT NULL CHECK (Quantity > 0),
        PRIMARY KEY (AttemptId, ProductId)
    );
    CREATE INDEX IX_WebStockReservations_Product ON dbo.WebStockReservations(ProductId) INCLUDE (Quantity);

    INSERT dbo.WebStockReservations (AttemptId, ProductId, Quantity)
    SELECT p.AttemptId, line.ProductId, SUM(line.Quantity)
    FROM dbo.WebVnpayPayments AS p
    CROSS APPLY OPENJSON(p.QuoteJson, CASE WHEN p.Purpose = 'Booking' THEN '$.Combos' ELSE '$' END)
        WITH (ProductId int '$.ProductId', Quantity int '$.Quantity') AS line
    JOIN dbo.Products AS product ON product.ProductId = line.ProductId
    WHERE p.State = 'Waiting' AND p.ExpiresAtUtc > SYSUTCDATETIME() AND line.Quantity > 0
    GROUP BY p.AttemptId, line.ProductId;
END;

IF COL_LENGTH(N'dbo.RefundRequests', N'IsDisruption') IS NULL
BEGIN
    ALTER TABLE dbo.RefundRequests ADD IsDisruption bit NOT NULL CONSTRAINT DF_RefundRequests_IsDisruption DEFAULT (0);
    ALTER TABLE dbo.RefundRequests DROP CONSTRAINT CK_RefundRequests_Review, CK_RefundRequests_Payout;
    ALTER TABLE dbo.RefundRequests WITH CHECK ADD CONSTRAINT CK_RefundRequests_Review CHECK
    (
        (Status IN ('Pending','Expired') AND ApprovedOrRejectedByUserId IS NULL AND ReviewedAtUtc IS NULL)
        OR (Status IN ('Approved','Rejected','Refunded','Expired') AND ApprovedOrRejectedByUserId IS NOT NULL
            AND ApprovedOrRejectedByUserId <> RequestedByUserId AND ReviewedAtUtc IS NOT NULL AND ReviewedAtUtc >= RequestedAtUtc)
    ), CONSTRAINT CK_RefundRequests_Payout CHECK
    (
        (Status IN ('Pending','Approved','Rejected','Expired') AND ProcessedByUserId IS NULL AND ProcessedAtUtc IS NULL
            AND RefundMethod IS NULL AND BankRefundReference IS NULL AND CashRefundShiftId IS NULL)
        OR (Status = 'Refunded' AND ProcessedByUserId IS NOT NULL AND ProcessedAtUtc IS NOT NULL AND ProcessedAtUtc >= ReviewedAtUtc
            AND ((PaidOrderAmount = RefundFee AND RefundMethod IS NULL AND BankRefundReference IS NULL AND CashRefundShiftId IS NULL)
                OR (PaidOrderAmount > RefundFee AND RefundMethod IS NOT NULL AND
                    ((RefundMethod = 'Cash' AND CashRefundShiftId IS NOT NULL AND BankRefundReference IS NULL)
                    OR (RefundMethod IN ('VietQR','VNPAY') AND CashRefundShiftId IS NULL
                        AND BankRefundReference IS NOT NULL AND LEN(BankRefundReference) > 0)))))
    );
    DROP INDEX UX_RefundRequests_ActiveOrder ON dbo.RefundRequests;
    CREATE UNIQUE INDEX UX_RefundRequests_ActiveOrder ON dbo.RefundRequests(OrderId)
        WHERE Status <> 'Rejected' AND Status <> 'Expired';
END;

IF COL_LENGTH(N'dbo.Orders', N'PaymentNeedsReview') IS NULL
BEGIN
    ALTER TABLE dbo.Orders ADD PaymentNeedsReview bit NOT NULL CONSTRAINT DF_Orders_PaymentNeedsReview DEFAULT (0);
    EXEC(N'UPDATE o SET PaymentNeedsReview = 1 FROM dbo.Orders AS o
        WHERE o.SalesChannel = ''Web'' AND o.Status = ''Paid'' AND o.BankReference LIKE ''WEB-%''
          AND NOT EXISTS (SELECT 1 FROM dbo.WebVnpayPayments AS p WHERE p.OrderId = o.OrderId AND p.State = ''Paid'');');
END;

IF COL_LENGTH(N'dbo.ShowtimeSeats', N'IsOpenForSale') IS NULL
BEGIN
    ALTER TABLE dbo.ShowtimeSeats ADD IsOpenForSale bit NOT NULL CONSTRAINT DF_ShowtimeSeats_IsOpenForSale DEFAULT (1);
    EXEC(N'UPDATE snapshot SET IsOpenForSale = s.IsActive FROM dbo.ShowtimeSeats AS snapshot
        JOIN dbo.Seats AS s ON snapshot.SeatId = s.SeatId
        JOIN dbo.Showtimes AS showtime ON snapshot.ShowtimeId = showtime.ShowtimeId
        WHERE showtime.StartsAtUtc > SYSUTCDATETIME();');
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

    IF EXISTS
    (
        SELECT 1 FROM inserted AS i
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
        FROM inserted GROUP BY MemberId
    )
    UPDATE m
    SET TierPoints = m.TierPoints + d.TierDelta,
        SpendablePoints = m.SpendablePoints + d.SpendableDelta
    FROM dbo.Members AS m JOIN Deltas AS d ON d.MemberId = m.MemberId;
END;';

COMMIT TRANSACTION;
