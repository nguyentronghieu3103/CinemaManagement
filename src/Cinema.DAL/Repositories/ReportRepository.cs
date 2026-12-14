using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public sealed record PaidOrderFact(int OrderId, DateTime PaidAtUtc, decimal Total, decimal Concessions, int Tickets);

public sealed record MovieTicketFact(int MovieId, string Title, int Tickets, decimal Revenue);

public sealed record GenreTicketFact(string Genre, int Tickets, decimal Revenue);

/// <summary>Truy vấn tổng hợp cho Dashboard và báo cáo doanh thu. Chỉ đọc.</summary>
public sealed class ReportRepository(CinemaDbContext db)
{
    private const string Paid = "Paid";

    public Task<List<PaidOrderFact>> PaidOrdersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        db.Orders.AsNoTracking()
            .Where(order => order.Status == Paid && order.PaidAtUtc >= fromUtc && order.PaidAtUtc < toUtc)
            .Select(order => new PaidOrderFact(
                order.OrderId,
                order.PaidAtUtc!.Value,
                order.TotalAmount ?? 0,
                db.OrderProducts.Where(line => line.OrderId == order.OrderId).Sum(line => line.LineAmount ?? 0),
                db.Tickets.Count(ticket => ticket.OrderId == order.OrderId && ticket.CancelledAtUtc == null)))
            .ToListAsync(ct);

    public async Task<List<MovieTicketFact>> MovieRevenueAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var tickets =
            from ticket in db.Tickets.AsNoTracking()
            join order in db.Orders on ticket.OrderId equals order.OrderId
            join showtime in db.Showtimes on ticket.ShowtimeId equals showtime.ShowtimeId
            where ticket.CancelledAtUtc == null && order.Status == Paid &&
                  order.PaidAtUtc >= fromUtc && order.PaidAtUtc < toUtc
            select new { showtime.MovieId, Paid = ticket.PaidAmount ?? 0 };

        var grouped = await tickets
            .GroupBy(ticket => ticket.MovieId)
            .Select(group => new { MovieId = group.Key, Tickets = group.Count(), Revenue = group.Sum(item => item.Paid) })
            .ToListAsync(ct);

        var ids = grouped.Select(item => item.MovieId).ToArray();
        var titles = await db.Movies.AsNoTracking().Where(movie => ids.Contains(movie.MovieId))
            .ToDictionaryAsync(movie => movie.MovieId, movie => movie.Title, ct);

        return grouped.Select(item => new MovieTicketFact(item.MovieId,
            titles.TryGetValue(item.MovieId, out var title) ? title : $"Phim #{item.MovieId}",
            item.Tickets, item.Revenue)).ToList();
    }

    /// <summary>Số vé còn hiệu lực và doanh thu vé theo thể loại phim, của các đơn đã thanh toán trong khoảng thời gian.</summary>
    public Task<List<GenreTicketFact>> GenreRevenueAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from ticket in db.Tickets.AsNoTracking()
         join order in db.Orders on ticket.OrderId equals order.OrderId
         join showtime in db.Showtimes on ticket.ShowtimeId equals showtime.ShowtimeId
         join movie in db.Movies on showtime.MovieId equals movie.MovieId
         where ticket.CancelledAtUtc == null && order.Status == Paid &&
               order.PaidAtUtc >= fromUtc && order.PaidAtUtc < toUtc
         select new { movie.Genre, Paid = ticket.PaidAmount ?? 0 })
        .GroupBy(item => item.Genre)
        .Select(group => new GenreTicketFact(group.Key, group.Count(), group.Sum(item => item.Paid)))
        .ToListAsync(ct);

    /// <summary>Tổng số ghế mở bán và số vé còn hiệu lực của các suất bắt đầu trong khoảng thời gian.</summary>
    public async Task<(int Seats, int Sold)> OccupancyAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var showtimeIds = db.Showtimes.AsNoTracking()
            .Where(showtime => showtime.SalesStatus != "Cancelled" &&
                               showtime.StartsAtUtc >= fromUtc && showtime.StartsAtUtc < toUtc)
            .Select(showtime => showtime.ShowtimeId);

        int seats = await db.ShowtimeSeats.AsNoTracking().CountAsync(seat => showtimeIds.Contains(seat.ShowtimeId), ct);
        int sold = await db.Tickets.AsNoTracking()
            .CountAsync(ticket => ticket.CancelledAtUtc == null && showtimeIds.Contains(ticket.ShowtimeId), ct);
        return (seats, sold);
    }

    public Task<int> PendingRefundsAsync(CancellationToken ct) =>
        db.RefundRequests.AsNoTracking().CountAsync(request => request.Status == "Pending", ct);
}
