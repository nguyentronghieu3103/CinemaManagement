using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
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

    /// <summary>Trạng thái hiện cho khách khi hóa đơn đang chờ hoàn tiền.</summary>
    internal static string CustomerStatus(bool showtimeCancelled, bool disrupted, bool approved) =>
        (showtimeCancelled ? "Suất đã hủy · " : disrupted ? "Ghế bị khóa · " : "") +
        (approved ? "Đã duyệt · Chờ hoàn tiền" : showtimeCancelled || disrupted ? "Chờ duyệt hoàn 100%" : "Chờ duyệt hoàn vé");

    internal static IQueryable<RefundRequest> Active(this IQueryable<RefundRequest> refunds) =>
        refunds.Where(r => !r.IsRecordedInstallment && r.Status != "Rejected" && r.Status != "Expired");

    /// <summary>
    /// Còn ai ngoài <paramref name="actor"/> duyệt được khoản hoàn không: Admin, hoặc Quản lý khi vai trò có quyền "Duyệt hoàn tiền".
    /// </summary>
    internal static Task<bool> HasOtherReviewerAsync(CinemaDbContext db, int actor, CancellationToken ct) =>
        db.UserAccounts.AnyAsync(user => user.UserAccountId != actor && user.IsActive && (user.RoleCode == "Admin" ||
            user.RoleCode == "Manager" && db.RolePermissions.Any(permission => permission.RoleCode == "Manager" &&
                permission.FeatureCode == "refunds" && permission.ActionCode == PermissionCatalog.Approve)), ct);

    /// <summary>Vé chưa dùng ở suất đã hủy mà hóa đơn chưa có khoản hoàn do rạp gây ra.</summary>
    internal static IQueryable<Ticket> MissingDisruptionRefunds(CinemaDbContext db) =>
        db.Tickets.Where(t => t.CancelledAtUtc == null && t.CheckedInAtUtc == null &&
            t.OrderNavigation.Showtime.SalesStatus == "Cancelled" && t.OrderNavigation.Status == "Paid" &&
            !t.OrderNavigation.PaymentNeedsReview && !t.OrderNavigation.RefundRequests.Any(r => r.IsDisruption &&
                (r.Status == "Pending" || r.Status == "Approved")));

    /// <summary>
    /// Rạp hủy suất hoặc khóa ghế: mỗi hóa đơn có đúng một khoản hoàn 100%. Khoản khách tự gửi còn chờ duyệt được thay thế;
    /// khoản đã duyệt được giữ lại để đối soát. Nơi gọi phải giữ khóa hoàn tiền của từng hóa đơn.
    /// Trả về các hóa đơn vừa được tạo khoản hoàn mới.
    /// </summary>
    internal static async Task<(int OrderId, decimal Amount, string Reason)[]> DisruptOrdersAsync(CinemaDbContext db,
        IReadOnlyCollection<(int OrderId, decimal Amount, string Reason)> orders, int actor, DateTime now, CancellationToken ct)
    {
        var ids = orders.Select(order => order.OrderId).ToArray();
        await db.RefundRequests.Where(r => ids.Contains(r.OrderId) && !r.IsDisruption && r.Status == "Approved")
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.IsDisruption, true)
                .SetProperty(r => r.DisruptedByUserId, (int?)actor), ct);
        var queued = await db.RefundRequests.Active()
            .Where(r => ids.Contains(r.OrderId) && r.IsDisruption).Select(r => r.OrderId).ToArrayAsync(ct);
        await db.RefundRequests.Where(r => ids.Contains(r.OrderId) && !r.IsDisruption && r.Status == "Pending")
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, "Expired"), ct);
        var added = orders.Where(order => !queued.Contains(order.OrderId)).ToArray();
        foreach (var order in added)
            QueueDisruption(db, order.OrderId, order.Amount, actor, now, order.Reason);
        return added;
    }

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
