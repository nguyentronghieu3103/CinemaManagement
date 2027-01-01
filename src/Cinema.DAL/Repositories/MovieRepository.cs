using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public sealed class MovieRepository(CinemaDbContext db)
{
    public async Task<ManagerMoviePage> PageAsync(string? status, string? licenseStatus, string? distributor, string? search,
        int page, int size, DateTime nowUtc, CancellationToken ct)
    {
        DateOnly today = CinemaLocalTime.DateOf(nowUtc);
        var query = db.Movies.AsNoTracking();
        if (status is not null)
            query = query.WithStatus(status, today);
        if (licenseStatus is not null)
            query = query.Where(movie => movie.LicenseStatus == licenseStatus);
        if (distributor is not null)
            query = query.Where(movie => movie.DistributorName == distributor);
        if (search is not null)
            query = query.Where(movie => movie.Title.Contains(search) || movie.Genre.Contains(search));

        int total = await query.CountAsync(ct);
        var items = await Rows(query
                .OrderByStatus(today)
                .ThenBy(movie => movie.Title)
                .ThenBy(movie => movie.MovieId)
                .Skip((page - 1) * size)
                .Take(size), nowUtc)
            .ToListAsync(ct);
        var genres = (await db.Movies.AsNoTracking().Select(movie => movie.Genre).Distinct().ToListAsync(ct))
            .SelectMany(ManagerMoviePage.SplitGenres).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        return new ManagerMoviePage(items, total, page, size, genres);
    }

    public Task<ManagerMovieRow?> RowAsync(int id, DateTime nowUtc, CancellationToken ct) =>
        Rows(db.Movies.AsNoTracking().Where(movie => movie.MovieId == id), nowUtc).SingleOrDefaultAsync(ct);

    /// <summary>Các suất chưa hủy, chưa bắt đầu của phim.</summary>
    public IQueryable<Showtime> Upcoming(int movieId, DateTime nowUtc) =>
        db.Showtimes.Where(showtime => showtime.MovieId == movieId && showtime.SalesStatus != "Cancelled" &&
            showtime.StartsAtUtc > nowUtc);

    private IQueryable<ManagerMovieRow> Rows(IQueryable<Movie> query, DateTime nowUtc)
    {
        DateOnly today = CinemaLocalTime.DateOf(nowUtc);
        return query.Select(movie => new ManagerMovieRow(
            movie.MovieId, movie.Title, movie.Genre, movie.DurationMinutes, movie.AgeRating, movie.DistributorName,
            movie.LicenseStartDate, movie.LicenseEndDate, movie.LicenseStatus,
            ManagerMovieStatus.Current(movie.ReleaseStatus, movie.LicenseStatus, movie.ReleaseDate,
                movie.LicenseStartDate, movie.LicenseEndDate, today),
            db.Showtimes.Count(showtime => showtime.MovieId == movie.MovieId),
            db.Showtimes.Count(showtime => showtime.MovieId == movie.MovieId &&
                showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > nowUtc),
            ManagerMovieStatus.StoppedByManager(movie.ReleaseStatus, movie.LicenseStatus, movie.LicenseEndDate, today)));
    }
}
