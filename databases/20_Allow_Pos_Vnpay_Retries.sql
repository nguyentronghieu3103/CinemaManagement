SET XACT_ABORT ON;
SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF OBJECT_ID(N'dbo.PosVnpayPayments', N'U') IS NULL
    THROW 51042, N'Run script 09 before upgrading POS VNPAY payments.', 1;

IF COL_LENGTH(N'dbo.PosVnpayPayments', N'Cancelled') IS NULL
BEGIN
    BEGIN TRANSACTION;

    ALTER TABLE dbo.PosVnpayPayments ADD Cancelled bit NOT NULL
        CONSTRAINT DF_PosVnpayPayments_Cancelled DEFAULT (0);

    -- Before this migration, each order had at most one attempt and cancellation was logged against the order.
    EXEC sys.sp_executesql N'
        UPDATE payment SET Cancelled = 1
        FROM dbo.PosVnpayPayments AS payment
        WHERE EXISTS (
            SELECT 1 FROM dbo.AuditLogs AS audit
            WHERE audit.ActionCode = N''PosQrCancelled'' AND audit.EntityType = N''Order''
              AND audit.EntityKey = CONVERT(nvarchar(20), payment.OrderId)
        );

        CREATE INDEX IX_PosVnpayPayments_OrderId ON dbo.PosVnpayPayments(OrderId);
        CREATE UNIQUE INDEX UX_PosVnpayPayments_CurrentOrder
            ON dbo.PosVnpayPayments(OrderId) WHERE Cancelled = 0;
    ';

    ALTER TABLE dbo.PosVnpayPayments DROP CONSTRAINT PK_PosVnpayPayments, UQ_PosVnpayPayments_Attempt;
    ALTER TABLE dbo.PosVnpayPayments ADD CONSTRAINT PK_PosVnpayPayments PRIMARY KEY (AttemptId);

    COMMIT TRANSACTION;
END;
