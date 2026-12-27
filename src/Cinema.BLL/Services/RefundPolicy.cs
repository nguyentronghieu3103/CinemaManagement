using System.Globalization;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

internal static class RefundPolicy
{
    internal static decimal Fee(decimal paid, int ticketCount, decimal feePerTicket) =>
        Math.Min(paid, ticketCount * feePerTicket);

    /// <summary>Ghi vào ReviewNote của yêu cầu "Expired" khi chính khách rút. Yêu cầu đã rút thì coi như chưa từng gửi.</summary>
    internal const string WithdrawnNote = "Khách đã rút yêu cầu.";

    internal static bool IsWithdrawn(RefundRequest refund) => refund is { Status: "Expired", ReviewNote: WithdrawnNote };

    /// <summary>Yêu cầu quyết định trạng thái hoàn tiền của một hóa đơn.</summary>
    internal static RefundRequest? Latest(IEnumerable<RefundRequest> refunds) => refunds
        .Where(r => !r.IsRecordedInstallment && !IsWithdrawn(r))
        .OrderByDescending(r => r.Status is "Approved" or "Pending").ThenByDescending(r => r.RefundRequestId).FirstOrDefault();

    /// <summary>
    /// Hóa đơn vé và các hóa đơn bắp nước mua thêm trên web của nó, theo thứ tự phải khóa. <paramref name="orderId"/> là hóa đơn nào cũng được.
    /// </summary>
    internal static async Task<(int TicketOrderId, int[] OrderIds)> TogetherAsync(CinemaDbContext db, int orderId, CancellationToken ct)
    {
        int root = await db.WebVnpayPayments.Where(p => p.AddOnOrderId == orderId && p.State == "Paid")
            .Select(p => (int?)p.OrderId).SingleOrDefaultAsync(ct) ?? orderId;
        var addOns = await db.WebVnpayPayments.Where(p => p.OrderId == root && p.AddOnOrderId != null && p.State == "Paid")
            .Select(p => p.AddOnOrderId!.Value).ToListAsync(ct);
        return (root, addOns.Append(root).Order().ToArray());
    }

    /// <summary>
    /// Vé và bắp nước mua thêm cùng trạng thái hoàn thì được duyệt, từ chối hoặc rút một lần.
    /// Khách chỉ xin hoàn bắp nước thì khoản đó đi riêng. Nơi gọi phải giữ khóa hoàn tiền của mọi hóa đơn.
    /// </summary>
    internal static async Task<List<RefundRequest>> GroupAsync(CinemaDbContext db, RefundRequest request, int ticketOrderId,
        int[] orderIds, CancellationToken ct)
    {
        if (request.IsDisruption)
            return [request];
        var group = await db.RefundRequests.Where(r => orderIds.Contains(r.OrderId) && r.Status == request.Status &&
            !r.IsDisruption && !r.IsRecordedInstallment).ToListAsync(ct);
        return group.Any(r => r.OrderId == ticketOrderId) ? group : [request];
    }

    /// <summary>Lời báo cho khách: vì sao bị từ chối, nhận tiền ở đâu, và các lần đã hoàn.</summary>
    internal static string? CustomerNote(string orderCode, string? paymentMethod, IReadOnlyCollection<RefundRequest> refunds)
    {
        var lines = refunds.Where(r => r.Status == "Refunded").OrderBy(r => r.ProcessedAtUtc).Select(r =>
            r.RefundAmount is not > 0 ? "Đã hủy vé. Đơn này không có tiền phải hoàn." :
            $"Đã hoàn {Money(r.RefundAmount.Value)} {(r.RefundMethod == "Cash" ? "tiền mặt tại quầy" : "qua chuyển khoản")} lúc " +
            $"{new DateTimeOffset(r.ProcessedAtUtc!.Value, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy}" +
            (r.BankRefundReference is { Length: > 0 } reference ? $", mã giao dịch {reference}." : ".")).ToList();
        if (Latest(refunds) is { Status: "Pending" or "Approved" or "Rejected" } latest)
        {
            decimal amount = latest.RefundAmount ?? latest.PaidOrderAmount - latest.RefundFee - latest.PriorPaidAmount;
            bool cash = paymentMethod == "Cash";
            lines.Add(latest.Status switch
            {
                "Rejected" => $"Lý do từ chối: {latest.ReviewNote}",
                _ when amount <= 0 => "Đơn này không có tiền phải hoàn.",
                "Approved" => cash ? $"Mang mã hóa đơn {orderCode} ra quầy nhận {Money(amount)}." : $"Rạp sẽ chuyển khoản {Money(amount)} cho bạn.",
                _ => (latest.IsDisruption || latest.RefundFee == 0 ? "" : $"Phí hoàn {Money(latest.RefundFee)}. ") + $"Dự kiến nhận {Money(amount)}. Khi được duyệt, " +
                    (cash ? $"mang mã hóa đơn {orderCode} ra quầy nhận tiền." : "rạp sẽ chuyển khoản cho bạn.")
            });
        }
        return lines.Count == 0 ? null : string.Join(" ", lines);
    }

    private static string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";

    internal const string RejectedStatus = "Hợp lệ · Yêu cầu hoàn bị từ chối";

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
