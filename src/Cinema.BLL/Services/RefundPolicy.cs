using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

internal static class RefundPolicy
{
    internal static decimal Fee(decimal paid, int ticketCount, decimal feePerTicket) =>
        Math.Min(paid, ticketCount * feePerTicket);

    internal static Task<int> ExpireAsync(CinemaDbContext db, DateTime now, CancellationToken ct, int? orderId = null) =>
        db.RefundRequests.Where(r => (!orderId.HasValue || r.OrderId == orderId) && !r.IsDisruption &&
                r.Status == "Pending" && r.Order.ShowtimeId != null &&
                r.Order.Status == "Paid" && r.Order.Showtime.StartsAtUtc <= now)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, "Expired"), ct);

    internal static IQueryable<RefundRequest> Active(this IQueryable<RefundRequest> refunds) =>
        refunds.Where(r => !r.IsRecordedInstallment && r.Status != "Rejected" && r.Status != "Expired");

    internal static void QueueDisruption(CinemaDbContext db, int orderId, decimal amount, int actor, DateTime now,
        string reason, RefundRequest? priorPayout = null)
    {
        db.RefundRequests.Add(new RefundRequest
        {
            OrderId = orderId, RequestCode = $"SC-{Guid.NewGuid():N}"[..32].ToUpperInvariant(),
            RequestedByUserId = actor, RequestedAtUtc = now, Reason = reason,
            Status = "Pending", PaidOrderAmount = amount, IsDisruption = true,
            PriorRefundRequestId = priorPayout?.RefundRequestId, PriorPaidAmount = priorPayout?.RefundAmount ?? 0
        });
    }
}
