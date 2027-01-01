using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;

namespace Cinema.DAL.Repositories;

/// <summary>Trạng thái chiếu theo ngày cho truy vấn; cùng quy tắc với ManagerMovieStatus.Current.</summary>
public static class MovieStatusQueries
{
    public static string StatusOn(this Movie movie, DateOnly today) => ManagerMovieStatus.Current(movie.ReleaseStatus,
        movie.LicenseStatus, movie.ReleaseDate, movie.LicenseStartDate, movie.LicenseEndDate, today);

    public static IQueryable<Movie> WithStatus(this IQueryable<Movie> movies, string status, DateOnly today) =>
        status switch
        {
            ManagerMovieStatus.Stopped => movies.Where(m => m.ReleaseStatus == ManagerMovieStatus.Stopped ||
                m.LicenseEndDate < today || m.LicenseStatus == MovieLicenseStatus.Suspended ||
                m.LicenseStatus == MovieLicenseStatus.Withdrawn),
            ManagerMovieStatus.NowShowing => movies.Where(m => m.ReleaseStatus != ManagerMovieStatus.Stopped &&
                m.LicenseStatus == MovieLicenseStatus.Approved && m.ReleaseDate <= today &&
                (m.LicenseStartDate == null || m.LicenseStartDate <= today) &&
                (m.LicenseEndDate == null || m.LicenseEndDate >= today)),
            _ => movies.Where(m => m.ReleaseStatus != ManagerMovieStatus.Stopped &&
                (m.LicenseEndDate == null || m.LicenseEndDate >= today) &&
                (m.LicenseStatus == MovieLicenseStatus.Pending || m.LicenseStatus == MovieLicenseStatus.Approved &&
                    (m.ReleaseDate == null || m.ReleaseDate > today || m.LicenseStartDate > today)))
        };

    /// <summary>Đang chiếu trước, rồi Sắp chiếu, cuối cùng Ngừng chiếu.</summary>
    public static IOrderedQueryable<Movie> OrderByStatus(this IQueryable<Movie> movies, DateOnly today) =>
        movies.OrderBy(m => m.ReleaseStatus == ManagerMovieStatus.Stopped || m.LicenseEndDate < today ||
                m.LicenseStatus == MovieLicenseStatus.Suspended || m.LicenseStatus == MovieLicenseStatus.Withdrawn ? 2
            : m.LicenseStatus == MovieLicenseStatus.Approved && m.ReleaseDate <= today &&
                (m.LicenseStartDate == null || m.LicenseStartDate <= today) ? 0 : 1);
}
