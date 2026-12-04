-- Thêm 40 hồ sơ mẫu để thử chức năng Thành viên tại quầy.
-- Chạy lại sẽ bỏ qua hồ sơ có mã, điện thoại hoặc email đã tồn tại.
USE [CinemaManagement];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_NAME() <> N'CinemaManagement' OR OBJECT_ID(N'dbo.Members', N'U') IS NULL
    OR OBJECT_ID(N'dbo.PointTransactions', N'U') IS NULL
    THROW 51043, N'Hãy chạy script tạo database và schema trước khi thêm thành viên mẫu.', 1;

DECLARE @Now datetime2(0) = SYSUTCDATETIME();
DECLARE @Demo TABLE
(
    MemberCode varchar(24) NOT NULL PRIMARY KEY,
    FullName nvarchar(120) NOT NULL,
    Phone varchar(20) NOT NULL,
    Email nvarchar(254) NULL,
    BirthDate date NOT NULL,
    GenderCode varchar(12) NULL,
    IsActive bit NOT NULL,
    TierCode varchar(12) NOT NULL,
    TierPoints bigint NOT NULL,
    SpendablePoints bigint NOT NULL
);
DECLARE @Inserted TABLE (MemberId int NOT NULL PRIMARY KEY, MemberCode varchar(24) NOT NULL);

INSERT INTO @Demo
SELECT
    'MEM-DEMO-' + RIGHT('000' + CONVERT(varchar(3), member.RowNumber), 3),
    member.FullName,
    '09000001' + RIGHT('00' + CONVERT(varchar(2), member.RowNumber), 2),
    CASE WHEN member.RowNumber % 3 <> 0 THEN CONCAT('cinema-member-', member.RowNumber, '@example.invalid') END,
    DATEADD(day, 97 * (member.RowNumber - 1), CONVERT(date, '1988-02-01')),
    member.GenderCode,
    CASE WHEN member.RowNumber IN (18, 31, 40) THEN 0 ELSE 1 END,
    CASE WHEN member.RowNumber <= 20 THEN 'Silver' WHEN member.RowNumber <= 32 THEN 'Gold' ELSE 'Diamond' END,
    CASE WHEN member.RowNumber <= 4 THEN 0
         WHEN member.RowNumber <= 20 THEN (member.RowNumber - 4) * 105
         WHEN member.RowNumber <= 32 THEN 2000 + (member.RowNumber - 21) * 180
         ELSE 5000 + (member.RowNumber - 33) * 210 END,
    CASE WHEN member.RowNumber <= 4 THEN 0
         WHEN member.RowNumber = 5 THEN 70
         WHEN member.RowNumber <= 20 THEN (member.RowNumber - 4) * 75
         WHEN member.RowNumber <= 32 THEN 250 + (member.RowNumber - 21) * 110
         ELSE 650 + (member.RowNumber - 33) * 150 END
FROM (VALUES
    (1,  N'Nguyễn Minh Anh',       'Female'),
    (2,  N'Trần Hoàng Nam',        'Male'),
    (3,  N'Lê Ngọc Linh',          'Female'),
    (4,  N'Phạm Gia Bảo',          'Male'),
    (5,  N'Võ Thanh Hà',           'Female'),
    (6,  N'Đặng Minh Quân',        'Male'),
    (7,  N'Bùi Thu Trang',         'Female'),
    (8,  N'Đỗ Đức Anh',            'Male'),
    (9,  N'Ngô Hà My',             'Female'),
    (10, N'Hồ Tuấn Kiệt',          'Male'),
    (11, N'Dương Khánh Linh',      'Female'),
    (12, N'Phan Quốc Huy',         'Male'),
    (13, N'Lý Bảo Trâm',           'Female'),
    (14, N'Trịnh Thành Đạt',       'Male'),
    (15, N'Nguyễn Hồng Nhung',     'Female'),
    (16, N'Trần Anh Dũng',         'Male'),
    (17, N'Lê Thảo Nguyên',        'Female'),
    (18, N'Phạm Quang Vinh',       'Male'),
    (19, N'Vũ Nhật Vy',            'Female'),
    (20, N'Đinh Hải Đăng',         'Male'),
    (21, N'Nguyễn Phương Mai',     'Female'),
    (22, N'Trần Đức Thịnh',        'Male'),
    (23, N'Lê Yến Nhi',            'Female'),
    (24, N'Phạm Minh Khang',       'Male'),
    (25, N'Võ Tú Uyên',            'Female'),
    (26, N'Bùi Thiên Phúc',        'Male'),
    (27, N'Đỗ Quỳnh Chi',          'Female'),
    (28, N'Ngô Gia Hưng',          'Male'),
    (29, N'Hồ Thanh Tâm',          NULL),
    (30, N'Phan Hữu Phước',        'Male'),
    (31, N'Dương Ngọc Hân',        'Female'),
    (32, N'Lý Tiến Đạt',           'Male'),
    (33, N'Nguyễn Hương Giang',    'Female'),
    (34, N'Trần Quốc Bảo',         'Male'),
    (35, N'Lê Mai Phương',         'Female'),
    (36, N'Phạm Xuân Hiếu',        'Male'),
    (37, N'Vũ An Nhiên',           'Female'),
    (38, N'Đặng Khánh Bình',       NULL),
    (39, N'Bùi Thanh Vy',          'Female'),
    (40, N'Đỗ Hoàng Long',         'Male')
) AS member (RowNumber, FullName, GenderCode);

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Members
        (MemberCode, FullName, Phone, Email, BirthDate, GenderCode,
         TermsAcceptedAtUtc, TermsVersion, IsActive, JoinedAtUtc)
    OUTPUT inserted.MemberId, inserted.MemberCode INTO @Inserted (MemberId, MemberCode)
    SELECT demo.MemberCode, demo.FullName, demo.Phone, demo.Email, demo.BirthDate, demo.GenderCode,
           @Now, '1', demo.IsActive, @Now
    FROM @Demo AS demo
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.Members AS existing WITH (UPDLOCK, HOLDLOCK)
        WHERE existing.MemberCode = demo.MemberCode OR existing.Phone = demo.Phone OR existing.Email = demo.Email
    );

    DECLARE @OperatorId int =
    (
        SELECT TOP (1) UserAccountId
        FROM dbo.UserAccounts
        WHERE IsActive = 1 AND RoleCode IN ('Employee', 'Manager', 'Admin')
        ORDER BY CASE WHEN LoginName = N'staff1' THEN 0 ELSE 1 END, UserAccountId
    );

    IF @OperatorId IS NOT NULL
    BEGIN
        -- Ghi điểm qua sổ giao dịch để trigger cập nhật hai số dư.
        INSERT INTO dbo.PointTransactions
            (MemberId, EntryType, TierPointsDelta, SpendablePointsDelta, Note, CreatedByUserId)
        SELECT added.MemberId, 'Adjust', demo.TierPoints, demo.SpendablePoints, N'Khởi tạo điểm demo', @OperatorId
        FROM @Inserted AS added
        INNER JOIN @Demo AS demo ON demo.MemberCode = added.MemberCode
        WHERE demo.TierPoints > 0 OR demo.SpendablePoints > 0;

        UPDATE member
        SET TierCode = demo.TierCode
        FROM dbo.Members AS member
        INNER JOIN @Inserted AS added ON added.MemberId = member.MemberId
        INNER JOIN @Demo AS demo ON demo.MemberCode = added.MemberCode
        WHERE demo.TierCode <> member.TierCode;
    END
    ELSE IF EXISTS (SELECT 1 FROM @Inserted)
        PRINT N'Chưa có tài khoản nội bộ. Các hồ sơ mới được tạo ở hạng Bạc với 0 điểm.';

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS InsertedMembers FROM @Inserted;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
