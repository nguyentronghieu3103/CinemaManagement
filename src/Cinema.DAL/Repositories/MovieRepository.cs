using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public sealed class MovieRepository(CinemaDbContext db)
{
    public async Task<ManagerMoviePage> PageAsync(string? status, string? search, int page, int size,
        DateTime nowUtc, CancellationToken ct)
    {
        DateOnly today = CinemaLocalTime.DateOf(nowUtc);
        var query = db.Movies.AsNoTracking();
        if (!string.IsNullOrEmpty(status))
            query = query.WithStatus(status, today);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(movie => movie.Title.Contains(search) || movie.Genre.Contains(search));

        int total = await query.CountAsync(ct);
        var items = await Rows(query
                .OrderByStatus(today)
                .ThenBy(movie => movie.Title)
                .ThenBy(movie => movie.MovieId)
                .Skip((page - 1) * size)
                .Take(size), nowUtc)
            .ToListAsync(ct);
        return new ManagerMoviePage(items, total, page, size);
    }

    public Task<ManagerMovieRow?> RowAsync(int id, DateTime nowUtc, CancellationToken ct) =>
        Rows(db.Movies.AsNoTracking().Where(movie => movie.MovieId == id), nowUtc).SingleOrDefaultAsync(ct);

    public Task<Movie?> TrackedAsync(int id, CancellationToken ct) =>
        db.Movies.SingleOrDefaultAsync(movie => movie.MovieId == id, ct);

    /// <summary>Số suất chưa hủy, chưa bắt đầu của phim.</summary>
    public Task<int> UpcomingShowtimesAsync(int movieId, DateTime nowUtc, CancellationToken ct) =>
        db.Showtimes.AsNoTracking().CountAsync(showtime => showtime.MovieId == movieId &&
            showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > nowUtc, ct);

    /// <summary>Các suất chưa hủy, chưa bắt đầu của phim, kèm số vé và tiền đã thu.</summary>
    public async Task<List<ManagerUpcomingShowtime>> UpcomingListAsync(int movieId, DateTime nowUtc, CancellationToken ct)
    {
        var rows = await db.Showtimes.AsNoTracking()
            .Where(showtime => showtime.MovieId == movieId && showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > nowUtc)
            .OrderBy(showtime => showtime.StartsAtUtc).ThenBy(showtime => showtime.ShowtimeId)
            .Select(showtime => new
            {
                showtime.ShowtimeId, Room = showtime.Auditorium.AuditoriumName, showtime.StartsAtUtc, showtime.SalesStatus,
                Sold = db.Tickets.Count(ticket => ticket.ShowtimeId == showtime.ShowtimeId && ticket.CancelledAtUtc == null),
                Orders = showtime.Orders.Count(order => order.Status == "Paid" && !order.PaymentNeedsReview),
                Amount = showtime.Orders.Where(order => order.Status == "Paid" && !order.PaymentNeedsReview)
                    .Sum(order => order.TotalAmount) ?? 0
            }).ToListAsync(ct);
        return rows.Select(row => new ManagerUpcomingShowtime(row.ShowtimeId, $"SC-{row.ShowtimeId}", row.Room,
            new DateTimeOffset(row.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset),
            row.SalesStatus, row.Sold, row.Orders, row.Amount)).ToList();
    }

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private IQueryable<ManagerMovieRow> Rows(IQueryable<Movie> query, DateTime nowUtc)
    {
        DateOnly today = CinemaLocalTime.DateOf(nowUtc);
        return query.Select(movie => new ManagerMovieRow(
            movie.MovieId, movie.Title, movie.Genre, movie.DurationMinutes, movie.AgeRating,
            movie.LicenseStartDate, movie.LicenseEndDate, movie.LicenseStatus,
            ManagerMovieStatus.Current(movie.ReleaseStatus, movie.LicenseStatus, movie.ReleaseDate,
                movie.LicenseStartDate, movie.LicenseEndDate, today),
            db.Showtimes.Count(showtime => showtime.MovieId == movie.MovieId &&
                showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > nowUtc)));
    }
}
