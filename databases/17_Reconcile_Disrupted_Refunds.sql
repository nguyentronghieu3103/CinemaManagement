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

IF COL_LENGTH(N'dbo.RefundRequests', N'PriorPaidAmount') IS NULL
BEGIN
    -- The old application could replace an approval with a second full approval.
    -- Neither approval proves that the corresponding bank transfer actually happened.
    SELECT incident.RefundRequestId AS IncidentRequestId, prior.RefundRequestId AS PriorRequestId,
           incident.OrderId, incident.RequestedByUserId AS DisruptedBy, incident.Status AS IncidentStatus
    INTO #ReplacedApprovals
    FROM dbo.RefundRequests AS incident
    CROSS APPLY (
        SELECT TOP (1) r.RefundRequestId, r.Status, r.IsDisruption, r.ApprovedOrRejectedByUserId
        FROM dbo.RefundRequests AS r
        WHERE r.OrderId = incident.OrderId AND r.RefundRequestId < incident.RefundRequestId
        ORDER BY r.RefundRequestId DESC
    ) AS prior
    WHERE incident.IsDisruption = 1 AND incident.Status IN ('Pending', 'Approved')
      AND prior.IsDisruption = 0 AND prior.Status = 'Expired' AND prior.ApprovedOrRejectedByUserId IS NOT NULL;

    IF EXISTS (SELECT 1 FROM #ReplacedApprovals WHERE IncidentStatus = 'Approved')
    BEGIN
        SELECT OrderId, PriorRequestId, IncidentRequestId FROM #ReplacedApprovals WHERE IncidentStatus = 'Approved';
        THROW 51117, N'Hai yêu cầu hoàn đã được duyệt cho cùng hóa đơn ở phiên bản cũ. Tạm dừng chi và đối chiếu hai chứng từ trước khi nâng cấp.', 1;
    END;

    ALTER TABLE dbo.RefundRequests ADD
        DisruptedByUserId int NULL REFERENCES dbo.UserAccounts(UserAccountId),
        IsRecordedInstallment bit NOT NULL CONSTRAINT DF_RefundRequests_Installment DEFAULT (0),
        PriorRefundRequestId int NULL REFERENCES dbo.RefundRequests(RefundRequestId),
        PriorPaidAmount decimal(19,0) NOT NULL CONSTRAINT DF_RefundRequests_PriorPaid DEFAULT (0);
    ALTER TABLE dbo.RefundRequests DROP COLUMN RefundAmount;
    EXEC(N'ALTER TABLE dbo.RefundRequests ADD RefundAmount AS (PaidOrderAmount - RefundFee - PriorPaidAmount);');
    DROP INDEX UX_RefundRequests_ActiveOrder ON dbo.RefundRequests;
    EXEC(N'CREATE UNIQUE INDEX UX_RefundRequests_ActiveOrder ON dbo.RefundRequests(OrderId, IsRecordedInstallment)
        WHERE Status <> ''Rejected'' AND Status <> ''Expired'';
        CREATE UNIQUE INDEX UX_RefundRequests_PriorPayout ON dbo.RefundRequests(PriorRefundRequestId)
        WHERE PriorRefundRequestId IS NOT NULL;
        ALTER TABLE dbo.RefundRequests ADD CONSTRAINT CK_RefundRequests_Installment CHECK (
            (DisruptedByUserId IS NULL OR (IsDisruption = 1 AND Status IN (''Approved'',''Refunded'')))
            AND (IsRecordedInstallment = 0 OR (DisruptedByUserId IS NOT NULL AND Status = ''Refunded'' AND RefundFee > 0))
            AND ((PriorRefundRequestId IS NULL AND PriorPaidAmount = 0)
                OR (IsDisruption = 1 AND DisruptedByUserId IS NULL AND PriorRefundRequestId IS NOT NULL
                    AND Status IN (''Pending'',''Approved'',''Refunded'') AND RefundFee = 0
                    AND PriorPaidAmount >= 0 AND PriorPaidAmount < PaidOrderAmount))
        );');

    -- Pending replacements could never authorize a payout. Reinstate the original approval.
    UPDATE r SET Status = 'Expired'
    FROM dbo.RefundRequests AS r JOIN #ReplacedApprovals AS p ON p.IncidentRequestId = r.RefundRequestId;
    EXEC(N'UPDATE r SET Status = ''Approved'', IsDisruption = 1, DisruptedByUserId = p.DisruptedBy
        FROM dbo.RefundRequests AS r JOIN #ReplacedApprovals AS p ON p.PriorRequestId = r.RefundRequestId;');
    DROP TABLE #ReplacedApprovals;
END;

EXEC(N'CREATE OR ALTER TRIGGER dbo.TR_RefundRequests_VerifyInstallment ON dbo.RefundRequests
AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted AS i
        JOIN dbo.RefundRequests AS prior WITH (UPDLOCK,HOLDLOCK) ON prior.OrderId = i.OrderId AND prior.IsRecordedInstallment = 1
        WHERE i.IsRecordedInstallment = 0 AND i.Status IN (''Pending'',''Approved'',''Refunded'')
            AND (i.PriorRefundRequestId IS NULL OR i.PriorRefundRequestId <> prior.RefundRequestId))
      OR EXISTS (SELECT 1 FROM inserted AS i WHERE i.PriorRefundRequestId IS NOT NULL AND NOT EXISTS (
          SELECT 1 FROM dbo.RefundRequests AS prior WHERE prior.RefundRequestId = i.PriorRefundRequestId
          AND prior.OrderId = i.OrderId AND prior.IsRecordedInstallment = 1 AND prior.RefundAmount = i.PriorPaidAmount))
        THROW 51118, N''Khoản bổ sung phải khớp với số tiền đã ghi nhận của cùng hóa đơn.'', 1;
END;');

EXEC sys.sp_updateextendedproperty @name = N'CinemaSchemaVersion', @value = 17;
COMMIT TRANSACTION;
