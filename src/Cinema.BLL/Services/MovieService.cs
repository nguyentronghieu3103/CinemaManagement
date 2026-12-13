using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Quản lý cập nhật trạng thái chiếu. Thông tin gốc và cấp phép phim thuộc quyền Admin.</summary>
public sealed class MovieService(MovieRepository movies)
{
    public Task<ManagerMoviePage> ListAsync(string? status, string? search, int page, int size, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(status) && !ManagerMovieStatus.All.Contains(status))
            throw BusinessRuleException.Invalid("invalid_status", "Trạng thái phim không hợp lệ.");
        return movies.PageAsync(string.IsNullOrWhiteSpace(status) ? null : status, search?.Trim(),
            Math.Clamp(page, 1, 100_000), Math.Clamp(size, 1, 100), DateTime.UtcNow, ct);
    }

    public async Task<ManagerMovieRow> UpdateStatusAsync(int id, ManagerMovieStatusInput input, CancellationToken ct)
    {
        string status = input?.Status ?? string.Empty;
        if (!ManagerMovieStatus.All.Contains(status))
            throw BusinessRuleException.Invalid("invalid_status", "Trạng thái phim không hợp lệ.");

        DateTime now = DateTime.UtcNow;
        var movie = await movies.TrackedAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");

        if (movie.ReleaseStatus != status)
        {
            var today = DateOnly.FromDateTime(now.Add(CinemaLocalTime.Offset));
            if (status == ManagerMovieStatus.NowShowing &&
                (movie.LicenseStatus != "Approved" || movie.LicenseStartDate is { } start && start > today || movie.LicenseEndDate is { } end && end < today))
                throw new BusinessRuleException("movie_not_licensed",
                    "Phim chưa được Admin cấp phép hoặc đã hết hạn bản quyền nên chưa thể chuyển sang Đang chiếu.");

            if (status == ManagerMovieStatus.Stopped)
            {
                int upcoming = await movies.UpcomingShowtimesAsync(id, now, ct);
                if (upcoming > 0)
                    throw new BusinessRuleException("movie_has_showtimes",
                        $"Phim còn {upcoming} suất sắp chiếu. Hãy hủy hoặc chờ các suất này kết thúc trước khi ngừng chiếu.");
            }

            movie.ReleaseStatus = status;
            await movies.SaveAsync(ct);
        }

        return await movies.RowAsync(id, now, ct)
            ?? throw BusinessRuleException.NotFound("movie_not_found", "Không tìm thấy phim.");
    }
}
