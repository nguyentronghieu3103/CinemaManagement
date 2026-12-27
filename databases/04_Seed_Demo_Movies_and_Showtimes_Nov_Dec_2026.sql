-- Dữ liệu phát triển/thử nghiệm cho màn hình chọn phim, suất chiếu và ghế.
-- Chạy sau 01, 02 và 03, hoặc khi đã có một tài khoản Admin/Manager đang hoạt động.
-- Lịch từ hôm nay đến 30 ngày tiếp theo theo giờ Việt Nam (UTC+7). Các cột thời gian lưu UTC.
-- Poster minh họa nằm trong Cinema.Web/wwwroot/images/posters/demo.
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

IF DB_NAME() <> N'CinemaManagement' OR OBJECT_ID(N'dbo.ShowtimeSeats', N'U') IS NULL
    THROW 51010, N'Hãy chạy script 01 và 02 trên database CinemaManagement trước.', 1;

DECLARE @FirstLocalDate date = CONVERT(date, DATEADD(hour, 7, SYSUTCDATETIME()));
DECLARE @LastLocalDate date = DATEADD(day, 30, @FirstLocalDate);
DECLARE @UtcOffsetMinutes int = 420;
DECLARE @TurnoverMinutes int = 15;
DECLARE @SlotsPerDay int = 40;
DECLARE @MovieCount int = 1000;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @SeedLockResult int;
    EXEC @SeedLockResult = sys.sp_getapplock
        @Resource = N'CinemaManagement.DemoPos.NovDec2026',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @SeedLockResult < 0
        THROW 51011, N'Không thể lấy khóa để nạp dữ liệu mẫu. Hãy thử lại.', 1;

    DECLARE @ApproverId int;
    SELECT TOP (1) @ApproverId = UserAccountId
    FROM dbo.UserAccounts
    WHERE IsActive = 1 AND RoleCode IN ('Admin', 'Manager')
    ORDER BY CASE RoleCode WHEN 'Admin' THEN 0 ELSE 1 END, UserAccountId;
    IF @ApproverId IS NULL
        THROW 51012, N'Cần một tài khoản Admin hoặc Manager đang hoạt động. Có thể chạy script 03 trước.', 1;

    DECLARE @RoomPlan TABLE (RoomNumber int PRIMARY KEY, Supports3D bit NOT NULL);
    INSERT INTO @RoomPlan VALUES (1,0), (2,1), (3,0), (4,1), (5,0), (6,1), (7,0), (8,1);

    INSERT dbo.Auditoriums (AuditoriumCode, AuditoriumName, Supports3D, [RowCount], ColumnCount)
    SELECT CONCAT('DEMO-POS-', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2)),
           CONCAT(N'Phòng ', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2)), roomPlan.Supports3D, 5, 8
    FROM @RoomPlan AS roomPlan
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.Auditoriums AS room
        WHERE room.AuditoriumCode = CONCAT('DEMO-POS-', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2))
    );

    UPDATE room
    SET AuditoriumName = CONCAT(N'Phòng ', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2))
    FROM dbo.Auditoriums AS room
    JOIN @RoomPlan AS roomPlan
        ON room.AuditoriumCode = CONCAT('DEMO-POS-', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2))
    WHERE room.AuditoriumName = CONCAT(N'Phòng mẫu ', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2));

    DECLARE @Rooms TABLE (RoomNumber int PRIMARY KEY, AuditoriumId int UNIQUE, Supports3D bit);
    INSERT @Rooms (RoomNumber, AuditoriumId, Supports3D)
    SELECT roomPlan.RoomNumber, room.AuditoriumId, room.Supports3D
    FROM @RoomPlan AS roomPlan
    JOIN dbo.Auditoriums AS room
        ON room.AuditoriumCode = CONCAT('DEMO-POS-', RIGHT(CONCAT('0', roomPlan.RoomNumber), 2))
    WHERE room.IsActive = 1 AND room.[RowCount] = 5 AND room.ColumnCount = 8;
    IF @@ROWCOUNT <> 8
        THROW 51013, N'Có phòng mẫu DEMO-POS không hoạt động hoặc có sơ đồ khác 5 hàng x 8 cột.', 1;

    INSERT dbo.Seats (AuditoriumId, SeatCode, RowNumber, ColumnNumber, SeatType)
    SELECT room.AuditoriumId, CONCAT(CHAR(64 + seatRow.RowNumber), RIGHT(CONCAT('0', seatColumn.ColumnNumber), 2)),
           seatRow.RowNumber, seatColumn.ColumnNumber, seatRow.SeatType
    FROM @Rooms AS room
    CROSS JOIN (VALUES (1,'Standard'), (2,'Standard'), (3,'Standard'), (4,'VIP'), (5,'Sweetbox'))
        AS seatRow (RowNumber, SeatType)
    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8)) AS seatColumn (ColumnNumber)
    WHERE (seatRow.SeatType <> 'Sweetbox' OR seatColumn.ColumnNumber % 2 = 1)
      AND NOT EXISTS
      (
          SELECT 1 FROM dbo.Seats AS existing
          WHERE existing.AuditoriumId = room.AuditoriumId
            AND existing.RowNumber = seatRow.RowNumber
            AND existing.ColumnNumber = seatColumn.ColumnNumber
      );

    DECLARE @MovieSeed TABLE
    (
        MovieNumber int PRIMARY KEY, ContractNumber nvarchar(80) UNIQUE,
        Title nvarchar(200), Genre nvarchar(80), AgeRating varchar(4), DurationMinutes smallint,
        PosterUrl nvarchar(1000)
    );

    INSERT @MovieSeed (MovieNumber, ContractNumber, Title, Genre, AgeRating, DurationMinutes, PosterUrl)
    SELECT movieSequence.MovieNumber, CONCAT(N'DEMO-POS-NOVDEC26-', RIGHT(CONCAT('0000', movieSequence.MovieNumber), 4)),
           CONCAT(theme.TitlePrefix, N' ', setting.TitleSuffix), theme.Genre, theme.AgeRating,
           85 + (movieSequence.MovieNumber * 13) % 56,
           CONCAT(N'/images/posters/demo/', CASE
               WHEN theme.Genre = N'Phiêu lưu' THEN N'adventure.jpg'
               WHEN theme.Genre IN (N'Trinh thám', N'Tội phạm', N'Giật gân', N'Kinh dị', N'Bí ẩn') THEN N'mystery.jpg'
               WHEN theme.Genre IN (N'Gia đình', N'Âm nhạc', N'Hài') THEN N'family.jpg'
               WHEN theme.Genre IN (N'Hoạt hình', N'Khoa học viễn tưởng', N'Viễn tưởng') THEN N'fantasy.jpg'
               WHEN theme.Genre = N'Hành động' THEN N'action.jpg'
               ELSE N'drama.jpg'
           END)
    FROM (VALUES
        (1,N'Bí mật',N'Trinh thám','C13'), (2,N'Dấu vết',N'Tội phạm','C16'),
        (3,N'Nhật ký',N'Chính kịch','K'), (4,N'Mùa hè',N'Gia đình','P'),
        (5,N'Bức thư',N'Tình cảm','K'), (6,N'Người lạ',N'Giật gân','C16'),
        (7,N'Lời hẹn',N'Lãng mạn','K'), (8,N'Bản đồ',N'Phiêu lưu','P'),
        (9,N'Bản nhạc',N'Âm nhạc','P'), (10,N'Cơn mưa',N'Chính kịch','C13'),
        (11,N'Giấc mơ',N'Hoạt hình','P'), (12,N'Tín hiệu',N'Khoa học viễn tưởng','C13'),
        (13,N'Lời nguyền',N'Kinh dị','C18'), (14,N'Hành trình',N'Phiêu lưu','K'),
        (15,N'Cuộc đua',N'Hành động','C16'), (16,N'Tiếng cười',N'Hài','P'),
        (17,N'Cuộc gặp',N'Tình cảm','K'), (18,N'Vệt sáng',N'Viễn tưởng','C13'),
        (19,N'Ngày trở về',N'Gia đình','P'), (20,N'Bóng tối',N'Bí ẩn','C16')
    ) AS theme (ThemeNumber, TitlePrefix, Genre, AgeRating)
    CROSS JOIN (VALUES
        (1,N'bên bờ sông'), (2,N'dưới chân đồi'), (3,N'ở phố cổ'), (4,N'trong đêm'),
        (5,N'giữa rừng thông'), (6,N'bên ga cuối'), (7,N'trên đảo vắng'), (8,N'ở làng biển'),
        (9,N'sau cánh cửa'), (10,N'cuối con hẻm'), (11,N'trước bình minh'), (12,N'bên hồ xanh'),
        (13,N'ở bến cảng'), (14,N'trong thung lũng'), (15,N'sau màn sương'), (16,N'dưới mái hiên'),
        (17,N'ở ngã ba'), (18,N'trên đỉnh núi'), (19,N'giữa cánh đồng'), (20,N'bên cây cầu'),
        (21,N'trong nhà kính'), (22,N'ở kho sách'), (23,N'giữa trời đông'), (24,N'ở chợ hoa'),
        (25,N'bên vách đá'), (26,N'trên chuyến tàu'), (27,N'trong hẻm núi'), (28,N'ở xóm nhỏ'),
        (29,N'sau ngọn hải đăng'), (30,N'dưới hàng me'), (31,N'trên mái nhà'), (32,N'trong vườn mưa'),
        (33,N'giữa phố đèn'), (34,N'tại quảng trường'), (35,N'ở công viên'), (36,N'bên quán cũ'),
        (37,N'dưới lòng đất'), (38,N'ở nhà hát'), (39,N'trong mùa gió'), (40,N'trên bãi cát'),
        (41,N'bên ngọn đèn'), (42,N'ở trạm gác'), (43,N'sau trận bão'), (44,N'trên sườn dốc'),
        (45,N'trong vịnh nhỏ'), (46,N'ở nông trại'), (47,N'dưới ánh trăng'), (48,N'ngoài thành phố'),
        (49,N'ở sân ga'), (50,N'giữa ngày nắng')
    ) AS setting (SettingNumber, TitleSuffix)
    CROSS APPLY (VALUES ((setting.SettingNumber - 1) * 20 + theme.ThemeNumber)) AS movieSequence (MovieNumber);

    INSERT dbo.Movies
    (
        Title, Genre, Synopsis, DurationMinutes, AgeRating, PosterUrl, ReleaseDate, DistributorName, ContractNumber,
        LicenseStartDate, LicenseEndDate, LicenseStatus, ReleaseStatus, ApprovedByUserId, ApprovedAtUtc
    )
    SELECT seed.Title, seed.Genre, CONCAT(N'Phim hư cấu dùng để thử nghiệm lịch chiếu. Thể loại: ', seed.Genre, N'.'),
           seed.DurationMinutes, seed.AgeRating, seed.PosterUrl,
           DATEADD(DAY, (seed.MovieNumber - 1) / @SlotsPerDay, @FirstLocalDate),
           N'Storyline Demo', seed.ContractNumber, DATEADD(DAY, -7, @FirstLocalDate), @LastLocalDate,
           'Approved', 'NowShowing', @ApproverId,
           DATEADD(MINUTE, -@UtcOffsetMinutes, DATEADD(DAY, -7, CAST(@FirstLocalDate AS datetime2(0))))
    FROM @MovieSeed AS seed
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Movies AS existing WHERE existing.ContractNumber = seed.ContractNumber);

    UPDATE movie
    SET PosterUrl = seed.PosterUrl
    FROM dbo.Movies AS movie
    JOIN @MovieSeed AS seed ON movie.ContractNumber = seed.ContractNumber
    WHERE NULLIF(LTRIM(RTRIM(movie.PosterUrl)), N'') IS NULL;

    UPDATE movie
    SET LicenseEndDate = @LastLocalDate
    FROM dbo.Movies AS movie
    JOIN @MovieSeed AS seed ON movie.ContractNumber = seed.ContractNumber
    WHERE movie.DistributorName = N'Storyline Demo' AND movie.LicenseStatus = 'Approved'
      AND movie.LicenseEndDate < @LastLocalDate;

    DECLARE @MovieIds TABLE (MovieNumber int PRIMARY KEY, MovieId int UNIQUE, DurationMinutes smallint);
    INSERT @MovieIds (MovieNumber, MovieId, DurationMinutes)
    SELECT seed.MovieNumber, movie.MovieId, movie.DurationMinutes
    FROM @MovieSeed AS seed
    JOIN dbo.Movies AS movie ON movie.ContractNumber = seed.ContractNumber;

    DECLARE @ShowtimeSeed TABLE
    (
        AuditoriumId int, StartsAtUtc datetime2(0), MovieId int, FormatCode varchar(4),
        EndsAtUtc datetime2(0), RoomBusyUntilUtc datetime2(0), SalesStatus varchar(16),
        PRIMARY KEY (AuditoriumId, StartsAtUtc)
    );

    INSERT @ShowtimeSeed
    SELECT room.AuditoriumId, startTime.StartsAtUtc, movie.MovieId,
           CASE WHEN room.Supports3D = 1 AND (calendarDay.MovieNumber + slot.SlotNumber) % 3 = 0 THEN '3D' ELSE '2D' END,
           DATEADD(MINUTE, movie.DurationMinutes, startTime.StartsAtUtc),
           DATEADD(MINUTE, movie.DurationMinutes + @TurnoverMinutes, startTime.StartsAtUtc),
           'OnSale'
    FROM @MovieSeed AS calendarDay
    CROSS JOIN @Rooms AS room
    CROSS JOIN (VALUES (1,510), (2,675), (3,840), (4,1005), (5,1170)) AS slot (SlotNumber, MinutesAfterMidnight)
    CROSS APPLY (VALUES (DATEADD(DAY, calendarDay.MovieNumber - 1, @FirstLocalDate))) AS localDate (ShowDate)
    CROSS APPLY (VALUES (DATEADD(MINUTE, slot.MinutesAfterMidnight - @UtcOffsetMinutes,
        CAST(localDate.ShowDate AS datetime2(0))))) AS startTime (StartsAtUtc)
    JOIN @MovieIds AS movie ON movie.MovieNumber =
        ((calendarDay.MovieNumber - 1) * @SlotsPerDay + (slot.SlotNumber - 1) * 8 + room.RoomNumber - 1) % @MovieCount + 1
    WHERE calendarDay.MovieNumber <= DATEDIFF(DAY, @FirstLocalDate, @LastLocalDate) + 1;

    INSERT dbo.Showtimes (MovieId, AuditoriumId, FormatCode, StartsAtUtc, EndsAtUtc, RoomBusyUntilUtc, SalesStatus, CreatedByUserId)
    SELECT planning.MovieId, planning.AuditoriumId, planning.FormatCode, planning.StartsAtUtc,
           planning.EndsAtUtc, planning.RoomBusyUntilUtc, planning.SalesStatus, @ApproverId
    FROM @ShowtimeSeed AS planning
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.Showtimes AS existing
        WHERE existing.AuditoriumId = planning.AuditoriumId
          AND ((existing.StartsAtUtc = planning.StartsAtUtc AND existing.MovieId = planning.MovieId)
               OR (existing.SalesStatus <> 'Cancelled' AND existing.StartsAtUtc < planning.RoomBusyUntilUtc
                   AND planning.StartsAtUtc < existing.RoomBusyUntilUtc))
    );

    DECLARE @Showtimes TABLE (ShowtimeId int PRIMARY KEY, AuditoriumId int);
    INSERT @Showtimes (ShowtimeId, AuditoriumId)
    SELECT result.ShowtimeId, result.AuditoriumId
    FROM @ShowtimeSeed AS planning
    JOIN dbo.Showtimes AS result ON result.AuditoriumId = planning.AuditoriumId
        AND result.StartsAtUtc = planning.StartsAtUtc AND result.MovieId = planning.MovieId;

    INSERT dbo.ShowtimeSeats (ShowtimeId, SeatId, AuditoriumId, SeatType)
    SELECT showtime.ShowtimeId, seat.SeatId, showtime.AuditoriumId, seat.SeatType
    FROM @Showtimes AS showtime
    JOIN dbo.Seats AS seat ON seat.AuditoriumId = showtime.AuditoriumId AND seat.IsActive = 1
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.ShowtimeSeats AS existing
        WHERE existing.ShowtimeId = showtime.ShowtimeId AND existing.SeatId = seat.SeatId
    );

    COMMIT TRANSACTION;

    SELECT (SELECT COUNT(*) FROM @MovieIds) AS DemoMovies,
           (SELECT COUNT(*) FROM @Rooms) AS DemoAuditoriums,
           (SELECT COUNT(*) FROM @Showtimes) AS DemoShowtimes,
           (SELECT COUNT(*) FROM @Showtimes AS showtime JOIN dbo.ShowtimeSeats AS seat
              ON seat.ShowtimeId = showtime.ShowtimeId) AS DemoShowtimeSeats,
           @FirstLocalDate AS FirstLocalDate, @LastLocalDate AS LastLocalDate;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
