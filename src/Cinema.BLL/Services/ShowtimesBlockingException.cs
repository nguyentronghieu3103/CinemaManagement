using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Thao tác bị chặn vì còn suất chiếu; kèm danh sách suất để biết suất nào đang vướng.</summary>
public sealed class ShowtimesBlockingException(string code, string message, IReadOnlyList<ManagerUpcomingShowtime> showtimes)
    : BusinessRuleException(code, message)
{
    public IReadOnlyList<ManagerUpcomingShowtime> Showtimes { get; } = showtimes;

    /// <summary>Còn suất thì chặn và trả về đúng các suất đang vướng.</summary>
    internal static async Task ThrowIfAnyAsync(CinemaDbContext db, IQueryable<Showtime> blocking, string code,
        Func<int, string> message, CancellationToken ct)
    {
        var rows = await blocking.ToImpactListAsync(db, ct);
        if (rows.Count > 0)
            throw new ShowtimesBlockingException(code, message(rows.Count) + " Hãy hủy các suất này trước.", rows);
    }
}
