SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    THROW 51041, N'Run the cinema schema script before installing VNPAY Sandbox.', 1;

IF OBJECT_ID(N'dbo.PosVnpayPayments', N'U') IS NULL
BEGIN
    BEGIN TRANSACTION;

    CREATE TABLE dbo.PosVnpayPayments
    (
        OrderId int NOT NULL CONSTRAINT PK_PosVnpayPayments PRIMARY KEY
            CONSTRAINT FK_PosVnpayPayments_Order REFERENCES dbo.Orders(OrderId),
        AttemptId uniqueidentifier NOT NULL CONSTRAINT UQ_PosVnpayPayments_Attempt UNIQUE,
        MemberId int NULL CONSTRAINT FK_PosVnpayPayments_Member REFERENCES dbo.Members(MemberId),
        CreatedAtUtc datetime2(0) NOT NULL,
        ExpiresAtUtc datetime2(0) NOT NULL,
        Amount decimal(19,0) NOT NULL,
        SeatsJson nvarchar(max) NOT NULL,
        State varchar(12) NOT NULL,
        GatewayReference varchar(15) NULL,
        CONSTRAINT CK_PosVnpayPayments_State CHECK (State IN ('Waiting','Paid','Failed','Review'))
    );

    ALTER TABLE dbo.Orders DROP CONSTRAINT CK_Orders_Payment;
    ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT CK_Orders_Payment CHECK
    (
        (Status IN ('Draft','PendingPayment','Cancelled') AND PaidAtUtc IS NULL
            AND PaymentMethod IS NULL AND BankReference IS NULL AND CashReceived IS NULL)
        OR (Status IN ('Paid','Refunded') AND PaidAtUtc IS NOT NULL AND PaidAtUtc >= CreatedAtUtc
            AND (
                (Subtotal = RewardDiscount AND PaymentMethod IS NULL
                    AND BankReference IS NULL AND CashReceived IS NULL)
                OR (Subtotal > RewardDiscount AND PaymentMethod IS NOT NULL
                    AND (
                        (PaymentMethod = 'Cash' AND SalesChannel = 'POS' AND BankReference IS NULL
                            AND CashReceived IS NOT NULL AND CashReceived >= Subtotal - RewardDiscount)
                        OR (PaymentMethod IN ('VietQR','VNPAY') AND BankReference IS NOT NULL
                            AND LEN(BankReference) > 0 AND CashReceived IS NULL)
                    ))
            ))
    );

    COMMIT TRANSACTION;
END;
