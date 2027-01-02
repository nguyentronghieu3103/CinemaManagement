using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>
/// Danh mục phim và bản quyền. Trạng thái chiếu tự tính theo ngày; Quản lý chỉ ngừng chiếu sớm hoặc cho chiếu lại.
/// </summary>
public sealed class MovieService(MovieRepository movies, CinemaDbContext db)
{
    private static readonly string[] AgeRatings = ["P", "K", "C13", "C16", "C18"];

    public Task<ManagerMoviePage> ListAsync(string? status, string? licenseStatus, string? distributor, string? search,
        int page, int size, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(status) && !ManagerMovieStatus.All.Contains(status))
            throw BusinessRuleException.Invalid("invalid_status", "Trạng thái phim không hợp lệ.");
        if (!string.IsNullOrWhiteSpace(licenseStatus) && !MovieLicenseStatus.All.Contains(licenseStatus))
            throw BusinessRuleException.Invalid("invalid_license_status", "Trạng thái cấp phép không hợp lệ.");
        return movies.PageAsync(Blank(status), Blank(licenseStatus), Blank(distributor), Blank(search),
            Math.Clamp(page, 1, 100_000), Math.Clamp(size, 1, 100), DateTime.UtcNow, ct);
    }

    public Task<List<ManagerUpcomingShowtime>> UpcomingShowtimesAsync(int id, CancellationToken ct) =>
        movies.Upcoming(id, DateTime.UtcNow).ToImpactListAsync(db, ct);

    public async Task<ManagerMovieDetail> GetAsync(int id, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var movie = await db.Movies.AsNoTracking().Include(m => m.ApprovedByUser)
                        .SingleOrDefaultAsync(m => m.MovieId == id, ct)
                    ?? throw MovieNotFound();
        int showtimes = await db.Showtimes.CountAsync(s => s.MovieId == id, ct);
        int upcoming = await movies.Upcoming(id, now).CountAsync(ct);
        return Detail(movie, showtimes, upcoming);
    }

    /// <summary>Thêm phim cùng thông tin bản quyền trong một lần lưu.</summary>
    public async Task<ManagerMovieDetail> CreateAsync(int actor, ManagerMovieSaveInput input, CancellationToken ct)
    {
        ValidateMovie(input?.Movie);
        ValidateLinks(input!.Movie);
        ValidateLicense(input.License, input.Movie.ReleaseDate, null);
        EnsureReleaseNotBeforeLicense(input.Movie.ReleaseDate, input.License.LicenseStart);
        if (input.Movie.ReleaseDate < Today())
            throw BusinessRuleException.Invalid("invalid_release_date", "Ngày khởi chiếu không được trước hôm nay.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var movie = new Movie
        {
            LicenseStatus = MovieLicenseStatus.Pending,
            ReleaseStatus = ManagerMovieStatus.ComingSoon
        };
        Apply(movie, input.Movie);
        db.Movies.Add(movie);
        await db.SaveChangesAsync(ct);
        Audit(actor, "MovieCreated", movie.MovieId.ToString(), new { movie.Title });
        await ApplyLicenseAsync(actor, movie, input.License, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(movie.MovieId, ct);
    }

    /// <summary>
    /// Lưu thông tin phim và bản quyền trong một lần: hoặc cả hai được lưu, hoặc không phần nào được lưu.
    /// Phần bản quyền không đổi thì không kiểm tra lại, nên phim hết hạn vẫn sửa được tóm tắt, poster…
    /// </summary>
    public async Task<ManagerMovieDetail> UpdateAsync(int actor, int id, ManagerMovieSaveInput input, CancellationToken ct)
    {
        ValidateMovie(input?.Movie);
        var (info, license) = (input!.Movie, input.License);
        if (license is null)
            throw BusinessRuleException.Invalid("invalid_license", "Thiếu thông tin bản quyền.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockMovieAsync(id, ct);
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        ValidateLinks(info, movie);
        DateTime now = DateTime.UtcNow;
        var upcoming = movies.Upcoming(id, now);
        bool licenseChanged = license.LicenseStatus != movie.LicenseStatus || license.LicenseStart != movie.LicenseStartDate ||
            license.LicenseEnd != movie.LicenseEndDate || Blank(license.DistributorName) != movie.DistributorName ||
            Blank(license.ContractNumber) != movie.ContractNumber;

        if (info.ReleaseDate != movie.ReleaseDate && info.ReleaseDate < Today())
            throw BusinessRuleException.Invalid("invalid_release_date", "Ngày khởi chiếu mới không được trước hôm nay.");
        if (licenseChanged)
            ValidateLicense(license, info.ReleaseDate, movie.LicenseStatus);
        else if (info.ReleaseDate != movie.ReleaseDate)
            EnsureReleaseWithinLicense(info.ReleaseDate, license.LicenseEnd);
        // Hai ngày giữ nguyên thì không kiểm tra, để phim cũ vẫn sửa được thông tin khác.
        if (info.ReleaseDate != movie.ReleaseDate || license.LicenseStart != movie.LicenseStartDate)
            EnsureReleaseNotBeforeLicense(info.ReleaseDate, license.LicenseStart);

        if (info.DurationMinutes != movie.DurationMinutes)
            await ShowtimesBlockingException.ThrowIfAnyAsync(db, upcoming, "movie_has_showtimes",
                count => $"Phim còn {count} suất sắp chiếu đã xếp theo thời lượng cũ nên chưa đổi được thời lượng.", ct);
        if (licenseChanged && license.LicenseStatus != MovieLicenseStatus.Approved)
            await ShowtimesBlockingException.ThrowIfAnyAsync(db, upcoming, "movie_has_showtimes",
                count => $"Phim còn {count} suất sắp chiếu nên chưa thu hồi cấp phép được.", ct);
        if (info.ReleaseDate != movie.ReleaseDate)
        {
            DateOnly release = info.ReleaseDate ?? DateOnly.MaxValue;
            await ShowtimesBlockingException.ThrowIfAnyAsync(db, upcoming.Where(s => DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) < release), "release_window",
                count => $"Có {count} suất sắp chiếu trước ngày khởi chiếu mới.", ct);
        }
        if (licenseChanged && license is { LicenseStatus: MovieLicenseStatus.Approved, LicenseStart: { } firstDay, LicenseEnd: { } lastDay })
            await ShowtimesBlockingException.ThrowIfAnyAsync(db, upcoming.Where(s => DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) < firstDay ||
                    DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) > lastDay), "license_window",
                count => $"Có {count} suất sắp chiếu nằm ngoài thời hạn bản quyền mới.", ct);

        Apply(movie, info);
        if (db.Entry(movie).State == EntityState.Modified)
            Audit(actor, "MovieUpdated", id.ToString(), new { movie.Title });
        if (licenseChanged)
            await ApplyLicenseAsync(actor, movie, license, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Chỉ xóa hẳn được phim chưa từng có suất chiếu; phim đã có suất thì ngừng chiếu.</summary>
    public async Task DeleteAsync(int actor, int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockMovieAsync(id, ct);
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        int showtimes = await db.Showtimes.CountAsync(s => s.MovieId == id, ct);
        if (showtimes > 0)
            throw new BusinessRuleException("movie_in_use",
                $"Phim đã có {showtimes} suất chiếu (kể cả suất đã qua) nên không xóa được để giữ lịch sử vé. Hãy dùng nút Ngừng chiếu.");
        db.Movies.Remove(movie);
        Audit(actor, "MovieDeleted", id.ToString(), new { movie.Title });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    /// <summary>Ngừng chiếu sớm hoặc cho chiếu lại; còn suất sắp chiếu thì phải hủy các suất đó trước.</summary>
    public async Task<ManagerMovieRow> SetStoppedAsync(int id, int actor, ManagerMovieStopInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_status", "Thiếu thông tin ngừng chiếu.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockMovieAsync(id, ct);
        DateTime now = DateTime.UtcNow;
        var movie = await db.Movies.SingleOrDefaultAsync(m => m.MovieId == id, ct) ?? throw MovieNotFound();
        DateOnly today = CinemaLocalTime.DateOf(now);

        if (input.Stopped != (movie.StatusOn(today) == ManagerMovieStatus.Stopped))
        {
            string before = ManagerMovieStatus.Display(movie.StatusOn(today));
            if (input.Stopped)
            {
                await ShowtimesBlockingException.ThrowIfAnyAsync(db, movies.Upcoming(id, now), "movie_has_showtimes",
                    count => $"Phim còn {count} suất sắp chiếu nên chưa ngừng chiếu được.", ct);
                movie.ReleaseStatus = ManagerMovieStatus.Stopped;
            }
            else
            {
                if (movie.LicenseEndDate < today)
                    throw new BusinessRuleException("license_expired",
                        $"Phim đã hết hạn bản quyền ngày {movie.LicenseEndDate:dd/MM/yyyy}. Hãy gia hạn bản quyền trước khi chiếu lại.");
                if (movie.LicenseStatus is MovieLicenseStatus.Suspended or MovieLicenseStatus.Withdrawn)
                    throw new BusinessRuleException("movie_not_licensed",
                        "Phim đang bị thu hồi cấp phép. Hãy chuyển cấp phép sang \"Cho phép chiếu\" trước khi chiếu lại.");
                // Bỏ dấu ngừng chiếu; Sắp chiếu hay Đang chiếu do ngày quyết định.
                movie.ReleaseStatus = ManagerMovieStatus.ComingSoon;
            }
            Audit(actor, input.Stopped ? "MovieStopped" : "MovieResumed", id.ToString(), new
            {
                movie.Title,
                changes = AuditDetails.Diff([("Trạng thái", before)], [("Trạng thái", ManagerMovieStatus.Display(movie.StatusOn(today)))])
            });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);

        return await movies.RowAsync(id, now, ct) ?? throw MovieNotFound();
    }

    /// <summary>Cùng khóa với lúc tạo suất và mở bán, để không có suất mới chen vào giữa lúc kiểm tra và lúc lưu.</summary>
    private Task LockMovieAsync(int id, CancellationToken ct) =>
        PosSeatHoldService.LockResourceAsync(db, $"Cinema.MovieLicense:{id}", ct);

    private static void ValidateMovie(ManagerMovieInput? input)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Genre))
            throw BusinessRuleException.Invalid("invalid_movie", "Cần nhập tên phim và thể loại.");
        if (input.Title.Trim().Length > 200 || input.Genre.Trim().Length > 80 || Length(input.CastText) > 600 ||
            Length(input.PosterUrl) > MovieMediaLinks.MaxLength || Length(input.TrailerUrl) > MovieMediaLinks.MaxLength)
            throw BusinessRuleException.Invalid("invalid_movie",
                "Tên phim tối đa 200 ký tự, thể loại 80, diễn viên 600, đường dẫn poster/trailer 1000.");
        if (input.DurationMinutes is < 1 or > 600)
            throw BusinessRuleException.Invalid("invalid_duration", "Thời lượng phải từ 1 đến 600 phút.");
        if (!AgeRatings.Contains(input.AgeRating))
            throw BusinessRuleException.Invalid("invalid_age_rating", "Phân loại độ tuổi chỉ gồm P, K, C13, C16, C18.");
    }

    private static void ValidateLinks(ManagerMovieInput input, Movie? saved = null)
    {
        if (!MovieMediaLinks.IsPosterValid(input.PosterUrl, saved?.PosterUrl))
            throw BusinessRuleException.Invalid("invalid_url", MovieMediaLinks.PosterError);
        if (!MovieMediaLinks.IsTrailerValid(input.TrailerUrl, saved?.TrailerUrl))
            throw BusinessRuleException.Invalid("invalid_url", MovieMediaLinks.TrailerError);
    }

    /// <summary>Muốn dừng phim thì dùng "Ngừng chiếu"; Tạm khóa và Ngừng phát hành chỉ còn ở phim cũ nên chỉ được giữ nguyên.</summary>
    private static void ValidateLicense(ManagerMovieLicenseInput? input, DateOnly? releaseDate, string? savedStatus)
    {
        if (input is null || !MovieLicenseStatus.Selectable.Contains(input.LicenseStatus) && input.LicenseStatus != savedStatus)
            throw BusinessRuleException.Invalid("invalid_license_status", "Trạng thái cấp phép không hợp lệ.");
        if (input.LicenseEnd is not null && input.LicenseStart is null)
            throw BusinessRuleException.Invalid("invalid_license_dates", "Có ngày hết hạn thì phải có ngày bắt đầu bản quyền.");
        if (input.LicenseStart is { } from && input.LicenseEnd is { } to && to < from)
            throw BusinessRuleException.Invalid("invalid_license_dates", "Ngày hết hạn phải sau ngày bắt đầu.");
        if (input.LicenseStatus == MovieLicenseStatus.Approved && (input.LicenseStart is null || input.LicenseEnd is null))
            throw BusinessRuleException.Invalid("license_dates_required", "Cấp phép chiếu cần có ngày bắt đầu và ngày hết hạn bản quyền.");
        if (Length(input.DistributorName) > 160 || Length(input.ContractNumber) > 80)
            throw BusinessRuleException.Invalid("invalid_license", "Tên nhà phát hành tối đa 160 ký tự, số hợp đồng tối đa 80 ký tự.");
        if (input.LicenseStatus == MovieLicenseStatus.Approved && input.LicenseEnd is { } end && end < Today())
            throw BusinessRuleException.Invalid("license_expired", "Ngày hết hạn bản quyền đã qua, không thể cấp phép chiếu.");
        EnsureReleaseWithinLicense(releaseDate, input.LicenseEnd);
    }

    private static void EnsureReleaseWithinLicense(DateOnly? releaseDate, DateOnly? licenseEnd)
    {
        if (releaseDate > licenseEnd)
            throw BusinessRuleException.Invalid("release_after_license", "Ngày khởi chiếu không được sau ngày hết hạn bản quyền.");
    }

    /// <summary>Phim đã khởi chiếu từ trước được bỏ qua, để ký lại bản quyền với kỳ hạn mới.</summary>
    private static void EnsureReleaseNotBeforeLicense(DateOnly? releaseDate, DateOnly? licenseStart)
    {
        if (releaseDate >= Today() && releaseDate < licenseStart)
            throw BusinessRuleException.Invalid("release_before_license", "Ngày khởi chiếu không được trước ngày bắt đầu bản quyền.");
    }

    private async Task ApplyLicenseAsync(int actor, Movie movie, ManagerMovieLicenseInput input, CancellationToken ct)
    {
        if (Blank(input.DistributorName) is { } distributorName)
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                IF NOT EXISTS (SELECT 1 FROM dbo.Distributors WHERE Name = {distributorName})
                    INSERT dbo.Distributors (Name) VALUES ({distributorName});
                """, ct);

        string oldStatus = movie.LicenseStatus;
        movie.DistributorName = Blank(input.DistributorName);
        movie.ContractNumber = Blank(input.ContractNumber);
        movie.LicenseStartDate = input.LicenseStart;
        movie.LicenseEndDate = input.LicenseEnd;
        movie.LicenseStatus = input.LicenseStatus;
        if (input.LicenseStatus == MovieLicenseStatus.Approved && oldStatus != MovieLicenseStatus.Approved)
        {
            movie.ApprovedByUserId = actor;
            movie.ApprovedAtUtc = TruncateSeconds(DateTime.UtcNow);
        }
        else if (input.LicenseStatus == MovieLicenseStatus.Pending)
        {
            // CK_Movies_Status: người duyệt và thời điểm duyệt cùng có hoặc cùng trống.
            movie.ApprovedByUserId = null;
            movie.ApprovedAtUtc = null;
        }

        Audit(actor, "MovieLicenseUpdated", movie.MovieId.ToString(),
            new { movie.Title, From = oldStatus, To = input.LicenseStatus, input.LicenseStart, input.LicenseEnd });
    }

    private static void Apply(Movie movie, ManagerMovieInput input)
    {
        movie.Title = input.Title.Trim();
        movie.Genre = input.Genre.Trim();
        movie.Synopsis = Blank(input.Synopsis);
        movie.CastText = Blank(input.CastText);
        movie.DurationMinutes = input.DurationMinutes;
        movie.AgeRating = input.AgeRating;
        movie.PosterUrl = Blank(input.PosterUrl);
        movie.TrailerUrl = Blank(input.TrailerUrl);
        movie.ReleaseDate = input.ReleaseDate;
    }

    private static ManagerMovieDetail Detail(Movie m, int showtimes, int upcoming) => new(
        m.MovieId, m.Title, m.Genre, m.Synopsis, m.CastText, m.DurationMinutes, m.AgeRating, m.PosterUrl, m.TrailerUrl,
        m.ReleaseDate, m.DistributorName, m.ContractNumber, m.LicenseStartDate, m.LicenseEndDate, m.LicenseStatus,
        m.StatusOn(Today()), m.ApprovedByUser?.DisplayName,
        m.ApprovedAtUtc is { } approved ? new DateTimeOffset(DateTime.SpecifyKind(approved, DateTimeKind.Utc)) : null,
        showtimes, upcoming, ManagerMovieStatus.StoppedByManager(m.ReleaseStatus, m.LicenseStatus, m.LicenseEndDate, Today()));

    private void Audit(int actor, string action, string key, object details) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = action, EntityType = "Movie", EntityKey = key,
            DetailsJson = AuditDetails.Json(details), OccurredAtUtc = DateTime.UtcNow
        });

    private static DateOnly Today() => CinemaLocalTime.DateOf(DateTime.UtcNow);

    private static DateTime TruncateSeconds(DateTime value) =>
        new(value.Ticks - value.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int Length(string? value) => value?.Trim().Length ?? 0;

    private static BusinessRuleException MovieNotFound() => BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
}
