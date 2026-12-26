using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Quản lý xem danh sách phim, ngừng chiếu sớm và chiếu lại. Thông tin gốc và cấp phép phim thuộc quyền Admin.</summary>
public sealed class MovieService(MovieRepository movies, CinemaDbContext db)
{
    public Task<ManagerMoviePage> ListAsync(string? status, string? search, int page, int size, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(status) && !ManagerMovieStatus.All.Contains(status))
            throw BusinessRuleException.Invalid("invalid_status", "Trạng thái phim không hợp lệ.");
        return movies.PageAsync(string.IsNullOrWhiteSpace(status) ? null : status, search?.Trim(),
            Math.Clamp(page, 1, 100_000), Math.Clamp(size, 1, 100), DateTime.UtcNow, ct);
    }

    public Task<List<ManagerUpcomingShowtime>> UpcomingShowtimesAsync(int id, CancellationToken ct) =>
        movies.UpcomingListAsync(id, DateTime.UtcNow, ct);

    public async Task<ManagerMovieRow> SetStoppedAsync(int id, int actor, ManagerMovieStopInput input, CancellationToken ct)
    {
        if (input is null)
            throw BusinessRuleException.Invalid("invalid_status", "Thiếu thông tin ngừng chiếu.");

        DateTime now = DateTime.UtcNow;
        var movie = await movies.TrackedAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
        DateOnly today = CinemaLocalTime.DateOf(now);

        if (input.Stopped != (movie.StatusOn(today) == ManagerMovieStatus.Stopped))
        {
            string before = ManagerMovieStatus.Display(movie.StatusOn(today));
            if (input.Stopped)
            {
                int upcoming = await movies.UpcomingShowtimesAsync(id, now, ct);
                if (upcoming > 0)
                    throw new BusinessRuleException("movie_has_showtimes",
                        $"Phim còn {upcoming} suất sắp chiếu. Hãy hủy hoặc chờ các suất này kết thúc trước khi ngừng chiếu.");
                movie.ReleaseStatus = ManagerMovieStatus.Stopped;
            }
            else
            {
                if (movie.LicenseEndDate < today)
                    throw new BusinessRuleException("license_expired",
                        $"Phim đã hết hạn bản quyền ngày {movie.LicenseEndDate:dd/MM/yyyy}. Admin cần gia hạn trước khi chiếu lại.");
                if (movie.LicenseStatus is AdminLicenseStatus.Suspended or AdminLicenseStatus.Withdrawn)
                    throw new BusinessRuleException("movie_not_licensed",
                        "Phim đang bị Admin tạm khóa hoặc ngừng phát hành. Admin cần cấp phép lại trước khi chiếu lại.");
                // Bỏ dấu ngừng chiếu; Sắp chiếu hay Đang chiếu do ngày quyết định.
                movie.ReleaseStatus = ManagerMovieStatus.ComingSoon;
            }
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actor, OccurredAtUtc = now, ActionCode = input.Stopped ? "MovieStopped" : "MovieResumed",
                EntityType = "Movie", EntityKey = id.ToString(),
                DetailsJson = AuditDetails.Json(new
                {
                    movie.Title,
                    changes = AuditDetails.Diff([("Trạng thái", before)], [("Trạng thái", ManagerMovieStatus.Display(movie.StatusOn(today)))])
                })
            });
            await movies.SaveAsync(ct);
        }

        return await movies.RowAsync(id, now, ct)
            ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
    }
}
