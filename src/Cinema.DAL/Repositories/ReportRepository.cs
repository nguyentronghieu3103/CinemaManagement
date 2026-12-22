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
        var sales = await db.Orders.AsNoTracking()
            .Where(order => !order.PaymentNeedsReview && (order.Status == Paid || order.Status == "Refunded") &&
                order.PaidAtUtc >= fromUtc && order.PaidAtUtc < toUtc)
            .Select(order => new PaidOrderFact(
                order.PaidAtUtc!.Value,
                order.TotalAmount ?? 0,
                (order.TotalAmount ?? 0) - order.TicketOrderNavigations.Sum(ticket => ticket.PaidAmount ?? ticket.FacePrice),
                order.TicketOrderNavigations.Count, false, order.ShowtimeId != null ? order.Showtime.MovieId : null,
                order.Showtime.Movie.Title, order.Showtime.Movie.Genre))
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
                refund.Order.Showtime.Movie.Genre
            }).ToListAsync(ct);
        // Allocate the cancellation fee to ticket revenue after reversing the concession portion.
        sales.AddRange(refunds.Select(refund => new PaidOrderFact(refund.At, -refund.Amount,
            -Math.Clamp(refund.Concessions, 0, refund.Amount), 0, true, refund.MovieId, refund.MovieTitle, refund.Genre)));
        return sales;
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

    public Task<int> PendingRefundsAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return db.RefundRequests.AsNoTracking().CountAsync(request => request.Status == "Pending" &&
            !request.Order.PaymentNeedsReview && (request.IsDisruption || request.Order.Showtime.StartsAtUtc > now), ct);
    }
}
