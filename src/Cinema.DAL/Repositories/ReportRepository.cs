using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public sealed record PaidOrderFact(DateTime OccurredAtUtc, decimal Total, decimal Concessions, int Tickets, bool IsRefund,
    int? MovieId, string? MovieTitle, string? Genre);

public sealed record MovieTicketFact(int MovieId, string Title, int Tickets, decimal Revenue);

public sealed record GenreTicketFact(string Genre, int Tickets, decimal Revenue);

/// <summary>Truy vấn tổng hợp cho Dashboard và báo cáo doanh thu. Chỉ đọc.</summary>
public sealed class ReportRepository(CinemaDbContext db)
{
    private const string Paid = "Paid";

    public async Task<List<PaidOrderFact>> PaidOrdersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        // Đơn chỉ bán bắp nước không có suất chiếu nhưng vẫn là doanh thu, nên phải nối ngoài.
        var sales = await (from order in db.Orders.AsNoTracking()
            join show in db.Showtimes on order.ShowtimeId equals (int?)show.ShowtimeId into shows
            from showtime in shows.DefaultIfEmpty()
            where !order.PaymentNeedsReview && (order.Status == Paid || order.Status == "Refunded") &&
                order.PaidAtUtc >= fromUtc && order.PaidAtUtc < toUtc
            select new PaidOrderFact(
                order.PaidAtUtc!.Value,
                order.TotalAmount ?? 0,
                (order.TotalAmount ?? 0) - order.TicketOrderNavigations.Sum(ticket => ticket.PaidAmount ?? ticket.FacePrice),
                order.TicketOrderNavigations.Count, false, showtime == null ? null : (int?)showtime.MovieId,
                showtime == null ? null : showtime.Movie.Title, showtime == null ? null : showtime.Movie.Genre))
            .ToListAsync(ct);
        var refunds = await db.RefundRequests.AsNoTracking()
            .Where(refund => refund.Status == "Refunded" && !refund.Order.PaymentNeedsReview &&
                refund.ProcessedAtUtc >= fromUtc && refund.ProcessedAtUtc < toUtc)
            .Select(refund => new
            {
                At = refund.ProcessedAtUtc!.Value,
                Amount = refund.RefundAmount ?? 0,
                Concessions = refund.PaidOrderAmount - refund.PriorPaidAmount -
                    refund.Order.TicketOrderNavigations.Sum(ticket => ticket.PaidAmount ?? ticket.FacePrice),
                MovieId = refund.Order.ShowtimeId != null ? (int?)refund.Order.Showtime.MovieId : null,
                MovieTitle = refund.Order.Showtime.Movie.Title,
                refund.Order.Showtime.Movie.Genre,
                Tickets = refund.Order.TicketOrderNavigations.Count
            }).ToListAsync(ct);
        // Allocate the cancellation fee to ticket revenue after reversing the concession portion.
        sales.AddRange(refunds.Select(refund => new PaidOrderFact(refund.At, -refund.Amount,
            -Math.Clamp(refund.Concessions, 0, refund.Amount), -refund.Tickets, true, refund.MovieId, refund.MovieTitle, refund.Genre)));
        return sales;
    }

    /// <summary>Doanh thu bắp nước từ trước đến nay, cùng cách tính với báo cáo doanh thu nhưng cộng ngay trong CSDL.</summary>
    public async Task<decimal> ConcessionRevenueAsync(CancellationToken ct)
    {
        var orders = db.Orders.AsNoTracking().Where(order => !order.PaymentNeedsReview &&
            (order.Status == Paid || order.Status == "Refunded") && order.PaidAtUtc != null);
        decimal total = await orders.SumAsync(order => order.TotalAmount ?? 0, ct);
        decimal tickets = await orders.SelectMany(order => order.TicketOrderNavigations)
            .SumAsync(ticket => ticket.PaidAmount ?? ticket.FacePrice, ct);
        var refunds = await db.RefundRequests.AsNoTracking()
            .Where(refund => refund.Status == "Refunded" && !refund.Order.PaymentNeedsReview && refund.ProcessedAtUtc != null)
            .Select(refund => new
            {
                Amount = refund.RefundAmount ?? 0,
                Concessions = refund.PaidOrderAmount - refund.PriorPaidAmount -
                    refund.Order.TicketOrderNavigations.Sum(ticket => ticket.PaidAmount ?? ticket.FacePrice)
            }).ToListAsync(ct);
        return total - tickets - refunds.Sum(refund => Math.Clamp(refund.Concessions, 0, refund.Amount));
    }

    /// <summary>Tổng số ghế mở bán và số vé còn hiệu lực của các suất bắt đầu trong khoảng thời gian.</summary>
    public async Task<(int Seats, int Sold)> OccupancyAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var showtimeIds = db.Showtimes.AsNoTracking()
            .Where(showtime => showtime.SalesStatus != "Cancelled" &&
                               showtime.StartsAtUtc >= fromUtc && showtime.StartsAtUtc < toUtc)
            .Select(showtime => showtime.ShowtimeId);

        int seats = await db.ShowtimeSeats.AsNoTracking().WithVisibleLayout()
            .CountAsync(seat => showtimeIds.Contains(seat.ShowtimeId) &&
                ((!seat.IsBlocked && seat.IsOpenForSale) || (seat.Ticket != null && seat.Ticket.CancelledAtUtc == null)), ct);
        int sold = await db.Tickets.AsNoTracking()
            .CountAsync(ticket => ticket.CancelledAtUtc == null && !ticket.OrderNavigation.PaymentNeedsReview &&
                showtimeIds.Contains(ticket.ShowtimeId), ct);
        return (seats, sold);
    }

    public Task<int> PendingRefundsAsync(CancellationToken ct) =>
        db.RefundRequests.AsNoTracking().AwaitingReview(db).CountAsync(ct);
}
