using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class VnpayReconciliationService(CinemaDbContext db, PosOrderService orders)
{
    private const string LegacyRejected = "LegacyPaymentRejected";

    public Task<LegacyWebPaymentReview[]> ListLegacyAsync(CancellationToken ct) =>
        UnverifiedOrders().AsNoTracking().OrderBy(o => o.PaidAtUtc).ThenBy(o => o.OrderId).Take(200)
            .Select(o => new LegacyWebPaymentReview(o.OrderId, o.OrderCode, o.TotalAmount ?? o.Subtotal,
                o.BankReference, o.PaidAtUtc)).ToArrayAsync(ct);

    public async Task ResolveLegacyAsync(int id, int actor, LegacyWebPaymentResolution input, CancellationToken ct)
    {
        string reference = input.Reference?.Trim() ?? "";
        string note = input.Note?.Trim() ?? "";
        if (reference.Length is < 1 or > 100 || note.Length is < 1 or > 400 ||
            reference.StartsWith("WEB-", StringComparison.OrdinalIgnoreCase))
            throw BusinessRuleException.Invalid("review_evidence_required", "Nhập mã chứng từ đối soát thực tế và ghi chú.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await PosOrderService.LockRefundAsync(db, id, ct);
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
        var order = await UnverifiedOrders().SingleOrDefaultAsync(o => o.OrderId == id, ct)
            ?? throw new BusinessRuleException("review_changed", "Đơn Web cũ không còn chờ đối soát.");
        if (order.ShowtimeId is int showtimeId)
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{showtimeId}", ct);
        if (!input.PaymentVerified && order.MemberId is int memberId)
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{memberId}", ct);

        string? previousReference = order.BankReference;
        var now = DateTime.UtcNow;
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = now, ActionCode = input.PaymentVerified ? "LegacyPaymentVerified" : LegacyRejected,
            EntityType = "Order", EntityKey = id.ToString(),
            DetailsJson = JsonSerializer.Serialize(new { Reference = reference, Note = note, PreviousReference = previousReference })
        });
        if (input.PaymentVerified)
        {
            if (await db.Orders.AnyAsync(o => o.BankReference == reference, ct))
                throw new BusinessRuleException("reference_used", "Mã giao dịch đã thuộc một đơn khác.");
            order.BankReference = reference;
            order.PaymentNeedsReview = false;
            if (await db.Showtimes.AnyAsync(s => s.ShowtimeId == order.ShowtimeId && s.SalesStatus == "Cancelled", ct))
            {
                await ExpireOpenRefundsAsync(id, ct);
                RefundPolicy.QueueDisruption(db, id, order.TotalAmount ?? order.Subtotal, actor, now,
                    "Suất chiếu đã hủy. Đơn Web cũ vừa xác minh đã thanh toán.");
            }
            else if (await db.Showtimes.AnyAsync(s => s.ShowtimeId == order.ShowtimeId && s.StartsAtUtc > now, ct) &&
                await db.Tickets.Where(t => t.OrderId == id && t.CancelledAtUtc == null)
                    .Join(db.Seats, t => t.SeatId, s => s.SeatId, (t, s) => s.IsActive).AnyAsync(active => !active, ct))
            {
                await ExpireOpenRefundsAsync(id, ct);
                RefundPolicy.QueueDisruption(db, id, order.TotalAmount ?? order.Subtotal, actor, now,
                    "Ghế đã bị khóa. Đơn Web cũ vừa xác minh đã thanh toán.");
            }
        }
        else
        {
            // The point ledger validates the audited decision inside this same transaction.
            await db.SaveChangesAsync(ct);
            await ExpireOpenRefundsAsync(id, ct);
            await db.Tickets.Where(t => t.OrderId == id && t.CheckedInAtUtc == null && t.CancelledAtUtc == null)
                .ExecuteUpdateAsync(set => set.SetProperty(t => t.CancelledAtUtc, now), ct);
            await orders.RestoreInventoryAndPointsAsync(id, order.MemberId, "LegacyPaymentRejected", actor, now, ct);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private IQueryable<Order> UnverifiedOrders() => db.Orders.Where(o => o.SalesChannel == "Web" &&
        o.Status == "Paid" && o.PaymentNeedsReview && !db.AuditLogs.Any(log => log.EntityType == "Order" &&
            log.EntityKey == o.OrderId.ToString() && log.ActionCode == LegacyRejected));

    private Task<int> ExpireOpenRefundsAsync(int id, CancellationToken ct) => db.RefundRequests
        .Where(r => r.OrderId == id && (r.Status == "Pending" || r.Status == "Approved"))
        .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, "Expired"), ct);

    /// <summary>Đơn "Cần đối soát" nằm trước các đơn chỉ hết hạn chờ.</summary>
    public async Task<VnpayReviewItem[]> ListAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var web = await (from payment in db.WebVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.State == "Review" || payment.State == "Waiting" && payment.ExpiresAtUtc <= now
            orderby payment.State == "Review" ? 0 : 1, payment.ExpiresAtUtc
            select new ReviewRow(payment.AttemptId, "Web", order.OrderCode, payment.Amount, payment.State,
                payment.GatewayReference, payment.ExpiresAtUtc,
                order.Member != null ? order.Member.FullName : order.CreatedByUser.DisplayName,
                order.Member != null ? order.Member.Phone : order.CreatedByUser.Phone,
                order.Showtime.Movie.Title, order.Showtime.Auditorium.AuditoriumName, (DateTime?)order.Showtime.StartsAtUtc))
            .Take(200).ToArrayAsync(ct);
        var pos = await (from payment in db.PosVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            join buyer in db.Members.AsNoTracking() on payment.MemberId ?? order.MemberId equals (int?)buyer.MemberId into buyers
            from member in buyers.DefaultIfEmpty()
            where payment.State == "Review" || payment.State == "Waiting" && payment.ExpiresAtUtc <= now
            orderby payment.State == "Review" ? 0 : 1, payment.ExpiresAtUtc
            select new ReviewRow(payment.AttemptId, "POS", order.OrderCode, payment.Amount, payment.State,
                payment.GatewayReference, payment.ExpiresAtUtc, member != null ? member.FullName : null,
                member != null ? member.Phone : null, order.Showtime.Movie.Title, order.Showtime.Auditorium.AuditoriumName,
                (DateTime?)order.Showtime.StartsAtUtc))
            .Take(200).ToArrayAsync(ct);
        return web.Concat(pos).OrderBy(row => row.State == "Review" ? 0 : 1).ThenBy(row => row.ExpiresAtUtc).Take(200)
            .Select(row => new VnpayReviewItem(row.AttemptId, row.Channel, row.OrderCode, row.Amount, row.State,
                row.GatewayReference, row.ExpiresAtUtc, row.Customer, row.Phone, row.StartsAtUtc is { } start
                    ? $"{start.Add(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy} · {row.Movie} · {row.Room}" : null)).ToArray();
    }

    private sealed record ReviewRow(Guid AttemptId, string Channel, string OrderCode, decimal Amount, string State,
        string? GatewayReference, DateTime ExpiresAtUtc, string? Customer, string? Phone, string? Movie, string? Room,
        DateTime? StartsAtUtc);

    public async Task ResolveAsync(Guid attemptId, int actor, VnpayReviewResolution input, CancellationToken ct)
    {
        string reference = input.Reference?.Trim() ?? "";
        string note = input.Note?.Trim() ?? "";
        if (input.Refunded && reference.Length == 0)
            throw BusinessRuleException.Invalid("review_evidence_required", "Đã hoàn tiền thì phải nhập mã giao dịch hoàn.");
        if (reference.Length > 100)
            throw BusinessRuleException.Invalid("review_evidence_required", "Mã đối soát tối đa 100 ký tự.");
        if (note.Length is < 1 or > 400)
            throw BusinessRuleException.Invalid("review_note_required", "Nhập ghi chú đối soát (tối đa 400 ký tự).");

        var now = DateTime.UtcNow;
        string state = input.Refunded ? "Resolved" : "Failed";
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        int updated = await db.WebVnpayPayments.Where(p => p.AttemptId == attemptId &&
                (p.State == "Review" || p.State == "Waiting" && p.ExpiresAtUtc <= now))
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.State, state), ct);
        if (updated == 0)
            updated = await db.PosVnpayPayments.Where(p => p.AttemptId == attemptId &&
                    (p.State == "Review" || p.State == "Waiting" && p.ExpiresAtUtc <= now))
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.State, state), ct);
        if (updated == 0)
            throw new BusinessRuleException("review_changed", "Giao dịch không còn chờ đối soát. Tải lại danh sách.");

        string? orderCode = await db.Orders.Where(order =>
                db.WebVnpayPayments.Any(payment => payment.AttemptId == attemptId && payment.OrderId == order.OrderId) ||
                db.PosVnpayPayments.Any(payment => payment.AttemptId == attemptId && payment.OrderId == order.OrderId))
            .Select(order => order.OrderCode).FirstOrDefaultAsync(ct);
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, ActionCode = "VnpayReconciled", EntityType = "VnpayPayment", EntityKey = attemptId.ToString("N"),
            OccurredAtUtc = now, DetailsJson = JsonSerializer.Serialize(new { OrderCode = orderCode, input.Refunded, Reference = reference, Note = note })
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
