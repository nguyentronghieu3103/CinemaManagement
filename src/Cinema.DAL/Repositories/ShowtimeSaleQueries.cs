using Cinema.DAL.Data;
using Cinema.DAL.Entities;

namespace Cinema.DAL.Repositories;

public static class ShowtimeSaleQueries
{
    public static IQueryable<Showtime> ForSaleAt(this IQueryable<Showtime> showtimes, CinemaDbContext db, DateTime utc) =>
        showtimes.Where(s => s.SalesStatus == "OnSale" && s.Auditorium.IsActive &&
            s.StartsAtUtc > utc.AddMinutes(db.CinemaSettings.Select(c => (int?)c.SalesCutoffMinutes).FirstOrDefault() ?? CinemaSetting.DefaultSalesCutoffMinutes) &&
            s.Movie.LicenseStatus == "Approved" && s.Movie.ReleaseStatus != "Stopped" &&
            (s.Movie.LicenseStartDate == null || DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) >= s.Movie.LicenseStartDate) &&
            (s.Movie.LicenseEndDate == null || DateOnly.FromDateTime(s.StartsAtUtc.AddHours(7)) <= s.Movie.LicenseEndDate));
}
