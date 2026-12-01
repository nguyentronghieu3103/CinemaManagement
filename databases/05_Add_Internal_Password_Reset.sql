USE [CinemaManagement];
GO

SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF DB_NAME() <> N'CinemaManagement' OR OBJECT_ID(N'dbo.UserAccounts', N'U') IS NULL
    THROW 51030, N'Hãy chạy script tạo database và bảng tài khoản trước.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.UserAccounts', N'CredentialVersion') IS NULL
        ALTER TABLE dbo.UserAccounts ADD CredentialVersion int NOT NULL
            CONSTRAINT DF_UserAccounts_CredentialVersion DEFAULT (1);

    IF OBJECT_ID(N'dbo.InternalPasswordResetOtps', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.InternalPasswordResetOtps
        (
            UserAccountId int NOT NULL CONSTRAINT PK_InternalPasswordResetOtps PRIMARY KEY
                CONSTRAINT FK_InternalPasswordResetOtps_UserAccounts REFERENCES dbo.UserAccounts(UserAccountId),
            ChallengeId uniqueidentifier NOT NULL,
            EmailAtIssue nvarchar(254) NULL,
            OtpMac binary(32) NOT NULL,
            IssuedAtUtc datetime2(0) NOT NULL,
            ExpiresAtUtc datetime2(0) NOT NULL,
            FailedAttempts tinyint NOT NULL CONSTRAINT DF_InternalPasswordResetOtps_FailedAttempts DEFAULT (0),
            ConsumedAtUtc datetime2(0) NULL,
            ResetTokenHash binary(32) NULL,
            ResetTokenExpiresAtUtc datetime2(0) NULL,
            ResetCompletedAtUtc datetime2(0) NULL,
            RequestWindowStartedAtUtc datetime2(0) NULL,
            RequestsInWindow tinyint NOT NULL CONSTRAINT DF_InternalPasswordResetOtps_RequestsInWindow DEFAULT (0),
            CONSTRAINT CK_InternalPasswordResetOtps_Validity
                CHECK (ExpiresAtUtc > IssuedAtUtc AND FailedAttempts <= 5)
        );
    END;

    IF COL_LENGTH(N'dbo.InternalPasswordResetOtps', N'EmailAtIssue') IS NULL
        ALTER TABLE dbo.InternalPasswordResetOtps ADD EmailAtIssue nvarchar(254) NULL;
    IF COL_LENGTH(N'dbo.InternalPasswordResetOtps', N'ResetTokenHash') IS NULL
        ALTER TABLE dbo.InternalPasswordResetOtps ADD ResetTokenHash binary(32) NULL;
    IF COL_LENGTH(N'dbo.InternalPasswordResetOtps', N'ResetTokenExpiresAtUtc') IS NULL
        ALTER TABLE dbo.InternalPasswordResetOtps ADD ResetTokenExpiresAtUtc datetime2(0) NULL;
    IF COL_LENGTH(N'dbo.InternalPasswordResetOtps', N'ResetCompletedAtUtc') IS NULL
        ALTER TABLE dbo.InternalPasswordResetOtps ADD ResetCompletedAtUtc datetime2(0) NULL;
    IF COL_LENGTH(N'dbo.InternalPasswordResetOtps', N'RequestWindowStartedAtUtc') IS NULL
        ALTER TABLE dbo.InternalPasswordResetOtps ADD RequestWindowStartedAtUtc datetime2(0) NULL;
    IF COL_LENGTH(N'dbo.InternalPasswordResetOtps', N'RequestsInWindow') IS NULL
        ALTER TABLE dbo.InternalPasswordResetOtps ADD RequestsInWindow tinyint NOT NULL
            CONSTRAINT DF_InternalPasswordResetOtps_RequestsInWindow DEFAULT (0);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.InternalPasswordResetOtps')
          AND name = N'UX_InternalPasswordResetOtps_ResetTokenHash')
    BEGIN
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UX_InternalPasswordResetOtps_ResetTokenHash
            ON dbo.InternalPasswordResetOtps(ResetTokenHash) WHERE ResetTokenHash IS NOT NULL;';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
