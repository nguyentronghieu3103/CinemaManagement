using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public sealed class MovieRepository(CinemaDbContext db)
{
    public async Task<ManagerMoviePage> PageAsync(string? status, string? search, int page, int size,
        DateTime nowUtc, CancellationToken ct)
    {
        var query = db.Movies.AsNoTracking();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(movie => movie.ReleaseStatus == status);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(movie => movie.Title.Contains(search) || movie.Genre.Contains(search));

        int total = await query.CountAsync(ct);
        var items = await Rows(query
                .OrderBy(movie => movie.ReleaseStatus == ManagerMovieStatus.NowShowing ? 0
                    : movie.ReleaseStatus == ManagerMovieStatus.ComingSoon ? 1 : 2)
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

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private IQueryable<ManagerMovieRow> Rows(IQueryable<Movie> query, DateTime nowUtc) =>
        query.Select(movie => new ManagerMovieRow(
            movie.MovieId, movie.Title, movie.Genre, movie.DurationMinutes, movie.AgeRating,
            movie.LicenseStartDate, movie.LicenseEndDate, movie.LicenseStatus, movie.ReleaseStatus,
            db.Showtimes.Count(showtime => showtime.MovieId == movie.MovieId &&
                showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > nowUtc)));
}
