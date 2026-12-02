SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Tickets', N'U') IS NULL
    THROW 51042, N'Run the cinema schema script before installing POS member discounts.', 1;

IF COL_LENGTH(N'dbo.Tickets', N'PosPointDiscount') IS NULL
BEGIN
    BEGIN TRANSACTION;

    ALTER TABLE dbo.Tickets ADD PosPointDiscount decimal(19,0) NOT NULL
        CONSTRAINT DF_Tickets_PosPointDiscount DEFAULT (0);

    ALTER TABLE dbo.Tickets DROP COLUMN RewardDiscount, PaidAmount;
    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.Tickets
            ADD RewardDiscount AS CONVERT(decimal(19,0),
                CASE WHEN MemberRewardId IS NULL THEN PosPointDiscount ELSE FacePrice END),
                PaidAmount AS CONVERT(decimal(19,0),
                CASE WHEN MemberRewardId IS NULL THEN FacePrice - PosPointDiscount ELSE 0 END);
        ALTER TABLE dbo.Tickets WITH CHECK ADD CONSTRAINT CK_Tickets_PosPointDiscount CHECK
            (PosPointDiscount BETWEEN 0 AND FacePrice AND
             (PosPointDiscount = 0 OR (MemberId IS NOT NULL AND MemberRewardId IS NULL)));';

    COMMIT TRANSACTION;
END;
