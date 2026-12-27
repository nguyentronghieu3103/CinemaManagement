using System.Globalization;
using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed record MovieReviewScore(int MovieId, int UserAccountId, int Stars);

/// <summary>Nơi lưu đánh giá phim. Web lưu trong tệp, không nằm trong cơ sở dữ liệu.</summary>
public interface IMovieReviewSource
{
    /// <summary>Mỗi khách một đánh giá cho mỗi phim.</summary>
    Task<IReadOnlyList<MovieReviewScore>> GetScoresAsync(CancellationToken ct = default);
}

/// <summary>Chỉ khách có vé đã qua cổng mới được đánh giá, và điểm phim chỉ tính từ những đánh giá đó.</summary>
public sealed class MovieReviewService(CinemaDbContext db, IMovieReviewSource source)
{
    public Task<bool> HasWatchedAsync(int userAccountId, int movieId, CancellationToken ct = default) =>
        Watched([userAccountId]).AnyAsync(x => x.MovieId == movieId, ct);

    /// <summary>Những khách trong danh sách đã xem phim này.</summary>
    public async Task<HashSet<int>> WatchersAsync(int movieId, IEnumerable<int> userAccountIds, CancellationToken ct = default) =>
        (await Watched(userAccountIds.Distinct().ToArray()).Where(x => x.MovieId == movieId)
            .Select(x => x.UserAccountId).Distinct().ToListAsync(ct)).ToHashSet();

    /// <summary>Điểm trung bình theo mã phim. Phim chưa có đánh giá thì không có trong danh sách.</summary>
    public async Task<IReadOnlyDictionary<int, double>> AveragesAsync(CancellationToken ct = default)
    {
        var scores = await source.GetScoresAsync(ct);
        if (scores.Count == 0) return new Dictionary<int, double>();
        var users = scores.Select(s => s.UserAccountId).Distinct().ToArray();
        var watched = (await Watched(users).Distinct().ToListAsync(ct)).Select(x => (x.UserAccountId, x.MovieId)).ToHashSet();
        return scores.Where(s => watched.Contains((s.UserAccountId, s.MovieId)))
            .GroupBy(s => s.MovieId)
            .ToDictionary(g => g.Key, g => g.Average(s => s.Stars));
    }

    public static string Format(double average) => average.ToString("0.0", CultureInfo.GetCultureInfo("vi-VN")) + "/5";

    private sealed class WatchedMovie
    {
        public int UserAccountId { get; init; }
        public int MovieId { get; init; }
    }

    private IQueryable<WatchedMovie> Watched(int[] userAccountIds) =>
        db.Tickets.AsNoTracking()
            .Where(t => t.CheckedInAtUtc != null && t.CancelledAtUtc == null)
            .Join(db.Orders, t => t.OrderId, o => o.OrderId, (t, o) => new { t.ShowtimeId, o.MemberId })
            .Join(db.Members, x => x.MemberId, m => (int?)m.MemberId, (x, m) => new { x.ShowtimeId, m.UserAccountId })
            .Where(x => x.UserAccountId != null && userAccountIds.Contains(x.UserAccountId.Value))
            .Join(db.Showtimes, x => x.ShowtimeId, s => s.ShowtimeId,
                (x, s) => new WatchedMovie { UserAccountId = x.UserAccountId!.Value, MovieId = s.MovieId });
}
