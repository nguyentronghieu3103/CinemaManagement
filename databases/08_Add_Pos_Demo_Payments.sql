IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    THROW 51040, N'Run the cinema schema script before installing demo payments.', 1;

IF OBJECT_ID(N'dbo.PosDemoPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PosDemoPayments
    (
        OrderId int NOT NULL CONSTRAINT PK_PosDemoPayments PRIMARY KEY
            CONSTRAINT FK_PosDemoPayments_Order REFERENCES dbo.Orders(OrderId),
        AttemptId uniqueidentifier NOT NULL CONSTRAINT UQ_PosDemoPayments_Attempt UNIQUE,
        MemberId int NULL CONSTRAINT FK_PosDemoPayments_Member REFERENCES dbo.Members(MemberId),
        ExpiresAtUtc datetime2(0) NOT NULL,
        Amount decimal(19,0) NOT NULL,
        SeatsJson nvarchar(max) NOT NULL,
        Cancelled bit NOT NULL
    );
END;
