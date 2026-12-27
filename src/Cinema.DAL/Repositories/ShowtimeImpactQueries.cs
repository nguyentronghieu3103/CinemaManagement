using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public static class ShowtimeImpactQueries
{
    /// <summary>Danh sách suất kèm số vé, số hóa đơn và số tiền phải hoàn nếu hủy, theo thứ tự giờ chiếu.</summary>
    public static async Task<List<ManagerUpcomingShowtime>> ToImpactListAsync(this IQueryable<Showtime> showtimes,
        CinemaDbContext db, CancellationToken ct)
    {
        var rows = await showtimes.AsNoTracking()
            .OrderBy(showtime => showtime.StartsAtUtc).ThenBy(showtime => showtime.ShowtimeId)
            .Select(showtime => new
            {
                showtime.ShowtimeId, Room = showtime.Auditorium.AuditoriumName, showtime.Movie.Title, showtime.StartsAtUtc,
                showtime.SalesStatus,
                Sold = db.Tickets.Count(ticket => ticket.ShowtimeId == showtime.ShowtimeId && ticket.CancelledAtUtc == null),
                Orders = showtime.Orders.Count(order => order.Status == "Paid" && !order.PaymentNeedsReview),
                Amount = showtime.Orders.Where(order => order.Status == "Paid" && !order.PaymentNeedsReview)
                    .Sum(order => order.TotalAmount) ?? 0
            }).ToListAsync(ct);
        return rows.Select(row => new ManagerUpcomingShowtime(row.ShowtimeId, $"SC-{row.ShowtimeId}", row.Room,
            new DateTimeOffset(row.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset),
            row.SalesStatus, row.Sold, row.Orders, row.Amount, row.Title)).ToList();
    }
}
