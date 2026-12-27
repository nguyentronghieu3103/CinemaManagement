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

IF OBJECT_ID(N'dbo.WebVnpayPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WebVnpayPayments
    (
        AttemptId uniqueidentifier NOT NULL PRIMARY KEY,
        OrderId int NOT NULL REFERENCES dbo.Orders(OrderId),
        AddOnOrderId int NULL REFERENCES dbo.Orders(OrderId),
        Purpose varchar(12) NOT NULL CHECK (Purpose IN ('Booking','AddOn')),
        State varchar(12) NOT NULL CHECK (State IN ('Waiting','Paid','Failed','Review','Resolved')),
        Amount decimal(19,0) NOT NULL CHECK (Amount >= 5000),
        CreatedAtUtc datetime2(0) NOT NULL,
        ExpiresAtUtc datetime2(0) NOT NULL,
        RequestJson nvarchar(max) NOT NULL,
        QuoteJson nvarchar(max) NOT NULL,
        GatewayReference varchar(15) NULL
    );
    CREATE INDEX IX_WebVnpayPayments_Order ON dbo.WebVnpayPayments(OrderId, Purpose, CreatedAtUtc);
    CREATE UNIQUE INDEX UX_WebVnpayPayments_Reference ON dbo.WebVnpayPayments(GatewayReference)
        WHERE GatewayReference IS NOT NULL AND State = 'Paid';
END;

IF COL_LENGTH(N'dbo.WebVnpayPayments', N'AddOnOrderId') IS NULL
    ALTER TABLE dbo.WebVnpayPayments ADD AddOnOrderId int NULL REFERENCES dbo.Orders(OrderId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.WebVnpayPayments') AND name = N'UX_WebVnpayPayments_AddOnOrder')
    EXEC(N'CREATE UNIQUE INDEX UX_WebVnpayPayments_AddOnOrder ON dbo.WebVnpayPayments(AddOnOrderId) WHERE AddOnOrderId IS NOT NULL;');

IF OBJECT_ID(N'dbo.CustomerVouchers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerVouchers
    (
        Code varchar(32) NOT NULL PRIMARY KEY,
        MemberId int NOT NULL REFERENCES dbo.Members(MemberId),
        RewardCode varchar(24) NOT NULL,
        UsedByOrderId int NULL REFERENCES dbo.Orders(OrderId)
    );
    INSERT dbo.CustomerVouchers (Code, MemberId, RewardCode)
    SELECT UPPER(SUBSTRING(t.Note, CHARINDEX(N'(Mã SL-', t.Note) + 4, 11)), t.MemberId,
        CASE t.SpendablePointsDelta WHEN -100 THEN 'FREE_2D_TICKET' WHEN -80 THEN 'COMBO_COUPLE' ELSE 'VOUCHER_40K' END
    FROM dbo.PointTransactions AS t
    WHERE t.EntryType = 'Redeem' AND t.Note LIKE N'Đổi quà:%(Mã SL-________)' AND
          t.SpendablePointsDelta IN (-100, -80, -40);
END;

IF OBJECT_ID(N'dbo.CK_PosVnpayPayments_State', N'C') IS NOT NULL
BEGIN
    ALTER TABLE dbo.PosVnpayPayments DROP CONSTRAINT CK_PosVnpayPayments_State;
    ALTER TABLE dbo.PosVnpayPayments WITH CHECK ADD CONSTRAINT CK_PosVnpayPayments_State
        CHECK (State IN ('Waiting','Paid','Failed','Review','Resolved'));
END;

IF COL_LENGTH(N'dbo.PosVnpayPayments', N'MemberRewardId') IS NULL
    ALTER TABLE dbo.PosVnpayPayments ADD MemberRewardId int NULL,
        FreeTicketDiscount decimal(19,0) NOT NULL CONSTRAINT DF_PosVnpay_FreeTicketDiscount DEFAULT 0;

IF COL_LENGTH(N'dbo.PosDemoPayments', N'MemberRewardId') IS NULL
    ALTER TABLE dbo.PosDemoPayments ADD MemberRewardId int NULL,
        FreeTicketDiscount decimal(19,0) NOT NULL CONSTRAINT DF_PosDemo_FreeTicketDiscount DEFAULT 0;

COMMIT TRANSACTION;
