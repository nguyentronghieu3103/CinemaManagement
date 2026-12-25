using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed record CustomerShowtimeSlotDto(
    int ShowtimeId,
    string Time,
    string DateIso,
    string DateDisplay,
    string Room,
    string Format,
    int SeatsLeft,
    int TotalSeats);

public sealed record CustomerMovieCardDto(
    int Id,
    string Title,
    string EnglishTitle,
    string Genre,
    int Duration,
    string Age,
    string AgeClass,
    string Poster,
    string Backdrop,
    string? TrailerId,
    string Synopsis,
    string Director,
    string Cast,
    string ReleaseDate,
    string Category,
    string[] Tags,
    string Format,
    string? Rating,
    string Language,
    IReadOnlyList<CustomerShowtimeSlotDto> Showtimes,
    string? SaleNotice);

public sealed record CustomerDatePillDto(
    string DateIso,
    string Key,
    string Dow,
    int ShowtimeCount);

public sealed record CustomerMovieDetailDto(
    CustomerMovieCardDto Movie,
    IReadOnlyList<CustomerDatePillDto> Dates,
    IReadOnlyDictionary<string, IReadOnlyList<CustomerShowtimeSlotDto>> ShowtimesByDate);

public sealed record CustomerCatalogPageDto(
    IReadOnlyList<CustomerMovieCardDto> Items,
    IReadOnlyList<string> Genres,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record CustomerScheduleMovieDto(
    int Id,
    string Title,
    string Genre,
    int Duration,
    string Age,
    string AgeClass,
    string Poster,
    string Format,
    string? Rating,
    string Language,
    IReadOnlyList<CustomerShowtimeSlotDto> Showtimes);

public sealed record CustomerScheduleDayDto(
    string SelectedDateIso,
    string SelectedDateDisplay,
    IReadOnlyList<CustomerDatePillDto> Dates,
    IReadOnlyList<CustomerScheduleMovieDto> Movies);

public sealed record CustomerMovieSearchItemDto(
    int Id,
    string Title,
    string Genre,
    string Age,
    string Format,
    string? Rating,
    string Poster,
    string? SaleNotice);

public sealed class CustomerMovieService(CinemaDbContext db, MovieReviewService reviews)
{
    private static readonly string[] VietnameseDows =
        ["CN", "T2", "T3", "T4", "T5", "T6", "T7"];

    public async Task<IReadOnlyList<CustomerMovieCardDto>> GetFeaturedMoviesAsync(
        string tab = "now",
        string? format = null,
        int take = 8,
        CancellationToken ct = default)
    {
        var page = await GetCatalogAsync(tab, format, null, "default", null, 1, Math.Clamp(take, 1, 24), ct);
        return page.Items;
    }

    public async Task<CustomerCatalogPageDto> GetCatalogAsync(
        string? tab,
        string? format,
        string? genre,
        string? sort,
        string? q,
        int page = 1,
        int pageSize = 24,
        CancellationToken ct = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 48);

        string normalizedTab = string.Equals(tab, "upcoming", StringComparison.OrdinalIgnoreCase)
            ? "upcoming"
            : "now";
        string normalizedFormat = (format ?? "all").Trim();
        string normalizedGenre = (genre ?? "all").Trim();
        string normalizedQuery = (q ?? string.Empty).Trim();

        var genres = await db.Movies.AsNoTracking()
            .Where(m => m.LicenseStatus == "Approved" && m.Genre != null && m.Genre != "")
            .Select(m => m.Genre)
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync(ct);

        IQueryable<Movie> query = db.Movies.AsNoTracking()
            .Where(m => m.LicenseStatus == "Approved");
        var salable = OnSaleShowtimes(nowUtc);

        DateOnly today = CinemaLocalTime.DateOf(nowUtc);
        if (normalizedTab == "now")
        {
            query = query.WithStatus(ManagerMovieStatus.NowShowing, today);
        }
        else
        {
            query = query.WithStatus(ManagerMovieStatus.ComingSoon, today);
        }

        if (!string.IsNullOrEmpty(normalizedFormat) && !normalizedFormat.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            salable = salable.Where(s => s.FormatCode == normalizedFormat);
            query = query.Where(m => salable.Any(s => s.MovieId == m.MovieId));
        }

        if (!string.IsNullOrEmpty(normalizedGenre) && !normalizedGenre.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.Genre != null && m.Genre.Contains(normalizedGenre));
        }

        if (!string.IsNullOrEmpty(normalizedQuery))
        {
            query = query.Where(m =>
                EF.Functions.Collate(m.Title, "Vietnamese_100_CI_AI").Contains(normalizedQuery) ||
                (m.Genre != null && EF.Functions.Collate(m.Genre, "Vietnamese_100_CI_AI").Contains(normalizedQuery)) ||
                (m.CastText != null && EF.Functions.Collate(m.CastText, "Vietnamese_100_CI_AI").Contains(normalizedQuery)));
        }

        int totalCount = await query.CountAsync(ct);
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var ratings = await reviews.AveragesAsync(ct);
        IOrderedQueryable<Movie> ordered = (sort ?? "default").ToLowerInvariant() switch
        {
            "duration" => query.OrderByDescending(m => m.DurationMinutes).ThenBy(m => m.MovieId),
            _ => normalizedTab == "now"
                // Phim chưa mở bán suất nào đứng sau phim đang bán vé.
                ? query.OrderByDescending(m => salable.Any(s => s.MovieId == m.MovieId))
                    .ThenBy(m => salable
                        .Where(s => s.MovieId == m.MovieId)
                        .Min(s => (DateTime?)s.StartsAtUtc))
                    .ThenBy(m => m.MovieId)
                : query.OrderBy(m => m.MovieId)
        };

        List<Movie> movies;
        if (string.Equals(sort, "rating", StringComparison.OrdinalIgnoreCase))
        {
            // Đánh giá không nằm trong cơ sở dữ liệu nên xếp theo mã phim ở đây rồi mới tải trang cần xem.
            var ids = (await ordered.Select(m => m.MovieId).ToListAsync(ct))
                .OrderByDescending(id => ratings.GetValueOrDefault(id))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToArray();
            var found = await query.Where(m => ids.Contains(m.MovieId)).ToDictionaryAsync(m => m.MovieId, ct);
            movies = ids.Where(found.ContainsKey).Select(id => found[id]).ToList();
        }
        else
        {
            movies = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        }

        var movieIds = movies.Select(m => m.MovieId).ToArray();
        var showtimesLookup = await LoadUpcomingShowtimesByMovieAsync(movieIds, nowUtc, ct);

        var items = movies
            .Select(m => MapMovieCard(m, showtimesLookup.TryGetValue(m.MovieId, out var slots) ? slots : [], ratings))
            .ToArray();

        return new CustomerCatalogPageDto(items, genres, page, pageSize, totalCount, totalPages);
    }

    public async Task<CustomerMovieDetailDto?> GetMovieDetailsAsync(int movieId, CancellationToken ct = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        var movie = await db.Movies.AsNoTracking()
            .SingleOrDefaultAsync(m => m.MovieId == movieId && m.LicenseStatus == "Approved", ct);

        if (movie is null) return null;

        var showtimesLookup = await LoadUpcomingShowtimesByMovieAsync([movieId], nowUtc, ct);
        var slots = showtimesLookup.TryGetValue(movieId, out var list) ? list : [];

        var byDate = slots
            .GroupBy(s => s.DateIso)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CustomerShowtimeSlotDto>)g.ToArray());

        var dates = BuildDatePills(byDate.Keys.Select(DateOnly.Parse).ToList(), byDate.ToDictionary(k => k.Key, v => v.Value.Count), nowUtc);
        var card = MapMovieCard(movie, slots, await reviews.AveragesAsync(ct));

        return new CustomerMovieDetailDto(card, dates, byDate);
    }

    public async Task<CustomerScheduleDayDto> GetShowtimesByDateAsync(
        DateOnly? date,
        string? format = null,
        string? timeSlot = null,
        string? q = null,
        CancellationToken ct = default)
    {
        if (date == DateOnly.MaxValue)
            throw BusinessRuleException.Invalid("invalid_date", "Ngày không hợp lệ.");
        DateTime nowUtc = DateTime.UtcNow;
        DateOnly todayLocal = DateOnly.FromDateTime(new DateTimeOffset(nowUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DateTime);

        // Build 7-day strip from today (or active dates if today has none)
        DateTime rangeStartUtc = new DateTimeOffset(todayLocal.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;
        DateTime rangeEndUtc = new DateTimeOffset(todayLocal.AddDays(8).ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;

        var upcomingDatesRaw = await OnSaleShowtimes(nowUtc)
            .Where(s => s.StartsAtUtc >= rangeStartUtc && s.StartsAtUtc < rangeEndUtc)
            .Select(s => s.StartsAtUtc)
            .ToListAsync(ct);

        var countByDateIso = upcomingDatesRaw
            .Select(utc => ToLocal(utc))
            .GroupBy(local => DateOnly.FromDateTime(local.DateTime).ToString("yyyy-MM-dd"))
            .ToDictionary(g => g.Key, g => g.Count());

        var stripDates = Enumerable.Range(0, 7)
            .Select(offset => todayLocal.AddDays(offset))
            .ToList();

        var datePills = stripDates.Select(d =>
        {
            string iso = d.ToString("yyyy-MM-dd");
            countByDateIso.TryGetValue(iso, out int cnt);
            return new CustomerDatePillDto(iso, d.ToString("dd/MM"), FormatDow(d, todayLocal), cnt);
        }).ToArray();

        // Pick requested date, or first date with showtimes, or today
        DateOnly selectedDate = date ?? (
            stripDates.FirstOrDefault(d => countByDateIso.GetValueOrDefault(d.ToString("yyyy-MM-dd")) > 0)
            is { Year: > 1 } firstActive ? firstActive : todayLocal);

        var startOfDay = new DateTimeOffset(selectedDate.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset);
        DateTime fromUtc = startOfDay.UtcDateTime;
        DateTime untilUtc = startOfDay.AddDays(1).UtcDateTime;

        string normalizedFormat = (format ?? "all").Trim();
        string normalizedQuery = (q ?? string.Empty).Trim();

        var query = OnSaleShowtimes(nowUtc)
            .Where(s => s.StartsAtUtc >= fromUtc && s.StartsAtUtc < untilUtc);

        if (!string.IsNullOrEmpty(normalizedFormat) && !normalizedFormat.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => s.FormatCode == normalizedFormat);
        }

        if (!string.IsNullOrEmpty(normalizedQuery))
        {
            query = query.Where(s =>
                EF.Functions.Collate(s.Movie.Title, "Vietnamese_100_CI_AI").Contains(normalizedQuery) ||
                (s.Movie.Genre != null && EF.Functions.Collate(s.Movie.Genre, "Vietnamese_100_CI_AI").Contains(normalizedQuery)));
        }

        var visibleSeats = db.ShowtimeSeats.WithVisibleLayout();
        var rows = await query
            .OrderBy(s => s.StartsAtUtc)
            .ThenBy(s => s.Movie.Title)
            .Select(s => new
            {
                s.ShowtimeId,
                s.MovieId,
                s.Movie.Title,
                s.Movie.Genre,
                s.Movie.DurationMinutes,
                s.Movie.AgeRating,
                s.Movie.PosterUrl,
                s.StartsAtUtc,
                s.FormatCode,
                Room = s.Auditorium.AuditoriumName,
                TotalSeats = visibleSeats.Count(seat => seat.ShowtimeId == s.ShowtimeId),
                SeatsLeft = visibleSeats.Count(seat =>
                    seat.ShowtimeId == s.ShowtimeId &&
                    !seat.IsBlocked &&
                    seat.Seat.IsActive &&
                    (seat.HoldUntilUtc == null || seat.HoldUntilUtc <= nowUtc) &&
                    !db.Tickets.Any(t => t.ShowtimeId == seat.ShowtimeId && t.SeatId == seat.SeatId && t.CancelledAtUtc == null))
            })
            .ToListAsync(ct);

        string slotFilter = (timeSlot ?? "all").Trim().ToLowerInvariant();
        var filtered = rows
            .Select(r =>
            {
                var local = ToLocal(r.StartsAtUtc);
                return new { Row = r, Local = local };
            })
            .Where(x => slotFilter switch
            {
                "morning" => x.Local.Hour < 12,
                "afternoon" => x.Local.Hour >= 12 && x.Local.Hour < 18,
                "evening" => x.Local.Hour >= 18,
                _ => true
            })
            .ToList();

        var ratings = await reviews.AveragesAsync(ct);
        var movies = filtered
            .GroupBy(x => new
            {
                x.Row.MovieId,
                x.Row.Title,
                x.Row.Genre,
                x.Row.DurationMinutes,
                x.Row.AgeRating,
                x.Row.PosterUrl
            })
            .Select(g =>
            {
                var slots = g.Select(x => new CustomerShowtimeSlotDto(
                    x.Row.ShowtimeId,
                    x.Local.ToString("HH:mm"),
                    DateOnly.FromDateTime(x.Local.DateTime).ToString("yyyy-MM-dd"),
                    x.Local.ToString("dd/MM"),
                    x.Row.Room,
                    x.Row.FormatCode,
                    x.Row.SeatsLeft,
                    x.Row.TotalSeats)).ToArray();

                var fmts = slots.Select(s => s.Format).Distinct().ToArray();
                return new CustomerScheduleMovieDto(
                    g.Key.MovieId,
                    g.Key.Title,
                    g.Key.Genre ?? "Điện ảnh",
                    g.Key.DurationMinutes,
                    NormalizeAge(g.Key.AgeRating),
                    GetAgeClass(g.Key.AgeRating),
                    NormalizePoster(g.Key.PosterUrl),
                    string.Join(" · ", fmts),
                    RatingText(ratings, g.Key.MovieId),
                    "Phụ đề Tiếng Việt",
                    slots);
            })
            .OrderBy(m => m.Showtimes.First().Time)
            .ThenBy(m => m.Title)
            .ToArray();

        return new CustomerScheduleDayDto(
            selectedDate.ToString("yyyy-MM-dd"),
            selectedDate.ToString("dd/MM/yyyy"),
            datePills,
            movies);
    }

    public async Task<IReadOnlyList<CustomerMovieSearchItemDto>> SearchMoviesAsync(
        string q,
        int take = 6,
        CancellationToken ct = default)
    {
        string term = (q ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(term)) return [];

        DateTime nowUtc = DateTime.UtcNow;
        DateOnly today = CinemaLocalTime.DateOf(nowUtc);
        var salable = OnSaleShowtimes(nowUtc);
        var ended = db.Movies.WithStatus(ManagerMovieStatus.Stopped, today);
        var items = await db.Movies.AsNoTracking()
            .Where(m => m.LicenseStatus == "Approved" &&
                        (EF.Functions.Collate(m.Title, "Vietnamese_100_CI_AI").Contains(term) ||
                         (m.Genre != null && EF.Functions.Collate(m.Genre, "Vietnamese_100_CI_AI").Contains(term))))
            .OrderByDescending(m => salable.Any(s => s.MovieId == m.MovieId))
            .ThenBy(m => ended.Any(e => e.MovieId == m.MovieId))
            .ThenBy(m => m.MovieId)
            .Take(Math.Clamp(take, 1, 12))
            .Select(m => new
            {
                Movie = m,
                Formats = salable
                    .Where(s => s.MovieId == m.MovieId)
                    .Select(s => s.FormatCode)
                    .Distinct()
                    .ToList()
            })
            .ToListAsync(ct);

        var ratings = await reviews.AveragesAsync(ct);
        return items.Select(x => new CustomerMovieSearchItemDto(
            x.Movie.MovieId,
            x.Movie.Title,
            x.Movie.Genre ?? "Điện ảnh",
            NormalizeAge(x.Movie.AgeRating),
            x.Formats.Count > 0 ? string.Join(" / ", x.Formats) : "2D",
            RatingText(ratings, x.Movie.MovieId),
            NormalizePoster(x.Movie.PosterUrl),
            SaleNotice(x.Movie.StatusOn(today), x.Formats.Count > 0))).ToArray();
    }

    private async Task<Dictionary<int, IReadOnlyList<CustomerShowtimeSlotDto>>> LoadUpcomingShowtimesByMovieAsync(
        int[] movieIds,
        DateTime nowUtc,
        CancellationToken ct)
    {
        if (movieIds.Length == 0) return [];

        var visibleSeats = db.ShowtimeSeats.WithVisibleLayout();
        var rows = await OnSaleShowtimes(nowUtc)
            .Where(s => movieIds.Contains(s.MovieId))
            .OrderBy(s => s.StartsAtUtc)
            .ThenBy(s => s.ShowtimeId)
            .Select(s => new
            {
                s.MovieId,
                s.ShowtimeId,
                s.StartsAtUtc,
                s.FormatCode,
                Room = s.Auditorium.AuditoriumName,
                TotalSeats = visibleSeats.Count(seat => seat.ShowtimeId == s.ShowtimeId),
                SeatsLeft = visibleSeats.Count(seat =>
                    seat.ShowtimeId == s.ShowtimeId &&
                    !seat.IsBlocked &&
                    seat.Seat.IsActive &&
                    (seat.HoldUntilUtc == null || seat.HoldUntilUtc <= nowUtc) &&
                    !db.Tickets.Any(t => t.ShowtimeId == seat.ShowtimeId && t.SeatId == seat.SeatId && t.CancelledAtUtc == null))
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.MovieId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CustomerShowtimeSlotDto>)g.Select(r =>
                {
                    var local = ToLocal(r.StartsAtUtc);
                    return new CustomerShowtimeSlotDto(
                        r.ShowtimeId,
                        local.ToString("HH:mm"),
                        DateOnly.FromDateTime(local.DateTime).ToString("yyyy-MM-dd"),
                        local.ToString("dd/MM"),
                        r.Room,
                        r.FormatCode,
                        r.SeatsLeft,
                        r.TotalSeats);
                }).ToArray());
    }

    private IQueryable<Showtime> OnSaleShowtimes(DateTime nowUtc) => db.Showtimes.AsNoTracking().ForSaleAt(db, nowUtc);

    private static CustomerMovieCardDto MapMovieCard(Movie m, IReadOnlyList<CustomerShowtimeSlotDto> showtimes,
        IReadOnlyDictionary<int, double> ratings)
    {
        var tags = showtimes.Select(s => s.Format).Distinct().ToArray();
        if (tags.Length == 0) tags = ["2D"];
        string poster = NormalizePoster(m.PosterUrl);
        string status = m.StatusOn(CinemaLocalTime.DateOf(DateTime.UtcNow));
        string category = status == ManagerMovieStatus.NowShowing ? "now"
            : status == ManagerMovieStatus.Stopped ? "ended"
            : "upcoming";

        return new CustomerMovieCardDto(
            m.MovieId,
            m.Title,
            string.IsNullOrWhiteSpace(m.DistributorName) ? "Storyline Cinema Release" : m.DistributorName,
            string.IsNullOrWhiteSpace(m.Genre) ? "Điện ảnh" : m.Genre,
            m.DurationMinutes,
            NormalizeAge(m.AgeRating),
            GetAgeClass(m.AgeRating),
            poster,
            poster,
            ExtractYoutubeId(m.TrailerUrl),
            string.IsNullOrWhiteSpace(m.Synopsis) ? "Tác phẩm điện ảnh đặc sắc đang được trình chiếu tại Storyline Cinema." : m.Synopsis,
            string.IsNullOrWhiteSpace(m.DistributorName) ? "Storyline Studios" : m.DistributorName,
            string.IsNullOrWhiteSpace(m.CastText) ? "Đang cập nhật dàn diễn viên" : m.CastText,
            m.ReleaseDate.HasValue ? m.ReleaseDate.Value.ToString("dd/MM/yyyy") : "Đang cập nhật",
            category,
            tags,
            string.Join(" / ", tags),
            RatingText(ratings, m.MovieId),
            "Phụ đề Tiếng Việt",
            showtimes,
            SaleNotice(status, showtimes.Count > 0));
    }

    private static IReadOnlyList<CustomerDatePillDto> BuildDatePills(
        List<DateOnly> activeDates,
        Dictionary<string, int> counts,
        DateTime nowUtc)
    {
        DateOnly todayLocal = DateOnly.FromDateTime(ToLocal(nowUtc).DateTime);
        var dates = activeDates.Count > 0
            ? activeDates.Distinct().OrderBy(d => d).Take(7).ToList()
            : Enumerable.Range(0, 7).Select(i => todayLocal.AddDays(i)).ToList();

        return dates.Select(d =>
        {
            string iso = d.ToString("yyyy-MM-dd");
            counts.TryGetValue(iso, out int c);
            return new CustomerDatePillDto(iso, d.ToString("dd/MM"), FormatDow(d, todayLocal), c);
        }).ToArray();
    }

    private static DateTimeOffset ToLocal(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);

    private static string FormatDow(DateOnly date, DateOnly today)
    {
        if (date == today) return "Hôm nay";
        if (date == today.AddDays(1)) return "Ngày mai";
        return VietnameseDows[(int)date.DayOfWeek];
    }

    private static string NormalizeAge(string? age) =>
        string.IsNullOrWhiteSpace(age) ? "P" : age.Trim().ToUpperInvariant();

    private static string GetAgeClass(string? age) => NormalizeAge(age) switch
    {
        "P" => "age-p",
        "K" => "age-k",
        "C13" or "T13" => "age-t13",
        "C16" or "T16" => "age-t16",
        "C18" or "T18" => "age-t18",
        _ => "age-t13"
    };

    private static string NormalizePoster(string? posterUrl) =>
        string.IsNullOrWhiteSpace(posterUrl) ? "/images/posters/demo/action.jpg" : posterUrl.Trim();

    private static string? RatingText(IReadOnlyDictionary<int, double> ratings, int movieId) =>
        ratings.TryGetValue(movieId, out double average) ? MovieReviewService.Format(average) : null;

    /// <summary>Lý do khách chưa mua được vé, hoặc null khi đang bán vé hay phim sắp chiếu.</summary>
    private static string? SaleNotice(string status, bool onSale) =>
        status == ManagerMovieStatus.Stopped ? "Đã ngừng chiếu"
        : status == ManagerMovieStatus.NowShowing && !onSale ? "Chưa mở bán"
        : null;

    /// <summary>Mã video YouTube, hoặc null khi phim không có trailer xem được.</summary>
    private static string? ExtractYoutubeId(string? trailerUrl)
    {
        if (string.IsNullOrWhiteSpace(trailerUrl)) return null;
        var match = Regex.Match(trailerUrl, @"(?:v=|youtu\.be/|embed/)([A-Za-z0-9_-]{11})");
        return match.Success ? match.Groups[1].Value : null;
    }
}
