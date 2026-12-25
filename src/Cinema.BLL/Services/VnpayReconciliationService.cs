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
    private const int MaxLookup = 50;
    private const string CounterSale = "Bắp nước tại quầy";

    public Task<LegacyWebPaymentReview[]> ListLegacyAsync(CancellationToken ct) =>
        UnverifiedOrders().AsNoTracking().OrderBy(o => o.PaidAtUtc).ThenBy(o => o.OrderId).Take(200)
            .Select(o => new LegacyWebPaymentReview(o.OrderId, o.OrderCode, o.TotalAmount ?? o.Subtotal,
                o.BankReference, o.PaidAtUtc)).ToArrayAsync(ct);

    public async Task ResolveLegacyAsync(int id, int actor, LegacyWebPaymentResolution input, CancellationToken ct)
    {
        string reference = input.Reference?.Trim() ?? "";
        string note = input.Note?.Trim() ?? "";
        if (PaymentReviewRules.LegacyReferenceError(reference) is { } referenceError)
            throw BusinessRuleException.Invalid("review_evidence_required", referenceError);
        if (PaymentReviewRules.NoteError(note) is { } noteError)
            throw BusinessRuleException.Invalid("review_note_required", noteError);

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
            // Đơn chỉ bán bắp nước không có suất chiếu.
            join show in db.Showtimes.AsNoTracking() on order.ShowtimeId equals (int?)show.ShowtimeId into shows
            from showtime in shows.DefaultIfEmpty()
            where payment.State == "Review" || payment.State == "Waiting" && payment.ExpiresAtUtc <= now
            orderby payment.State == "Review" ? 0 : 1, payment.ExpiresAtUtc
            select new ReviewRow(payment.AttemptId, "POS", order.OrderCode, payment.Amount, payment.State,
                payment.GatewayReference, payment.ExpiresAtUtc, member != null ? member.FullName : null,
                member != null ? member.Phone : null, showtime == null ? null : showtime.Movie.Title,
                showtime == null ? null : showtime.Auditorium.AuditoriumName, showtime == null ? null : (DateTime?)showtime.StartsAtUtc))
            .Take(200).ToArrayAsync(ct);
        return web.Concat(pos).OrderBy(row => row.State == "Review" ? 0 : 1).ThenBy(row => row.ExpiresAtUtc).Take(200)
            .Select(row => new VnpayReviewItem(row.AttemptId, row.Channel, row.OrderCode, row.Amount, row.State,
                row.GatewayReference, row.ExpiresAtUtc, row.Customer, row.Phone, row.StartsAtUtc is { } start
                    ? $"{start.Add(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy} · {row.Movie} · {row.Room}" : CounterSale)).ToArray();
    }

    /// <summary>Tra theo số điện thoại, mã đơn hoặc mã giao dịch VNPAY. Không sửa gì.</summary>
    public async Task<PosVnpayLookupItem[]> LookupAsync(string? search, CancellationToken ct)
    {
        string term = search?.Trim() ?? "";
        if (term.Length is < 4 or > 100)
            throw new PosPaymentException("invalid_search", "Nhập ít nhất 4 ký tự của số điện thoại, mã đơn hoặc mã giao dịch VNPAY.");

        var web = await (from payment in db.WebVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            let phone = order.Member != null ? order.Member.Phone : order.CreatedByUser.Phone
            where order.OrderCode.Contains(term) || payment.GatewayReference == term || phone != null && phone.Contains(term)
            orderby payment.CreatedAtUtc descending
            select new LookupRow(payment.AttemptId, "Web", order.OrderCode, payment.CreatedAtUtc, payment.ExpiresAtUtc,
                order.Member != null ? order.Member.FullName : order.CreatedByUser.DisplayName, phone,
                order.Showtime.Movie.Title, (DateTime?)order.Showtime.StartsAtUtc, payment.Amount, payment.State, payment.GatewayReference, false))
            .Take(MaxLookup).ToArrayAsync(ct);
        var pos = await (from payment in db.PosVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            join buyer in db.Members.AsNoTracking() on payment.MemberId ?? order.MemberId equals (int?)buyer.MemberId into buyers
            from member in buyers.DefaultIfEmpty()
            // Đơn chỉ bán bắp nước không có suất chiếu.
            join show in db.Showtimes.AsNoTracking() on order.ShowtimeId equals (int?)show.ShowtimeId into shows
            from showtime in shows.DefaultIfEmpty()
            where order.OrderCode.Contains(term) || payment.GatewayReference == term || member != null && member.Phone.Contains(term)
            orderby payment.CreatedAtUtc descending
            select new LookupRow(payment.AttemptId, "POS", order.OrderCode, payment.CreatedAtUtc, payment.ExpiresAtUtc,
                member != null ? member.FullName : null, member != null ? member.Phone : null,
                showtime == null ? null : showtime.Movie.Title, showtime == null ? null : (DateTime?)showtime.StartsAtUtc,
                payment.Amount, payment.State, payment.GatewayReference, payment.Cancelled))
            .Take(MaxLookup).ToArrayAsync(ct);
        var rows = web.Concat(pos).OrderByDescending(row => row.CreatedAtUtc).Take(MaxLookup).ToArray();

        string[] resolvedKeys = rows.Where(row => row.State == "Resolved").Select(row => row.AttemptId.ToString("N")).ToArray();
        var refunds = (await db.AuditLogs.AsNoTracking()
                .Where(log => log.ActionCode == "VnpayReconciled" && log.EntityType == "VnpayPayment" && resolvedKeys.Contains(log.EntityKey))
                .Select(log => new { log.EntityKey, log.OccurredAtUtc, log.DetailsJson }).ToArrayAsync(ct))
            .GroupBy(log => log.EntityKey, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.MaxBy(log => log.OccurredAtUtc)!, StringComparer.OrdinalIgnoreCase);
        var now = DateTime.UtcNow;
        return rows.Select(row =>
        {
            string state = VnpayAttempts.CustomerState(row.State, row.ExpiresAtUtc, now);
            string detail = state switch
            {
                PosVnpayLookupState.Paid => "VNPAY đã thu tiền và đơn đã có hóa đơn. Tìm mã đơn ở danh sách hóa đơn.",
                PosVnpayLookupState.Refunded => refunds.TryGetValue(row.AttemptId.ToString("N"), out var log)
                    ? $"Rạp đã hoàn lúc {Local(log.OccurredAtUtc):HH:mm dd/MM/yyyy}{RefundReference(log.DetailsJson)}." : "Rạp đã hoàn tiền cho khách.",
                PosVnpayLookupState.NotCharged => row.Cancelled
                    ? "Mã QR đã được hủy tại quầy. VNPAY chưa báo có tiền." : "VNPAY chưa thu tiền của giao dịch này.",
                PosVnpayLookupState.Waiting => $"Khách còn trả được đến {Local(row.ExpiresAtUtc):HH:mm}.",
                _ when row.State == "Waiting" => "VNPAY chưa báo kết quả. Admin sẽ kiểm tra khách đã trả tiền chưa.",
                _ => row.Cancelled ? "Khách trả bằng mã QR đã hủy nên không có thêm vé. Chờ Admin hoàn tiền."
                    : "Giao dịch chưa ra vé. Admin sẽ kiểm tra và hoàn nếu khách đã bị trừ tiền."
            };
            return new PosVnpayLookupItem(row.Channel, row.OrderCode, Local(row.CreatedAtUtc), row.Customer, row.Phone,
                row.StartsAtUtc is { } start ? $"{Local(start):HH:mm dd/MM/yyyy} · {row.Movie}" : CounterSale,
                row.Amount, state, row.GatewayReference, detail);
        }).ToArray();
    }

    private static DateTimeOffset Local(DateTime utc) => new DateTimeOffset(utc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);

    private static string RefundReference(string? detailsJson)
    {
        try
        {
            using var details = JsonDocument.Parse(detailsJson ?? "{}");
            return details.RootElement.TryGetProperty("Reference", out var value) && value.GetString() is { Length: > 0 } reference
                ? $", mã hoàn {reference}" : "";
        }
        catch (JsonException)
        {
            return "";
        }
    }

    private sealed record LookupRow(Guid AttemptId, string Channel, string OrderCode, DateTime CreatedAtUtc,
        DateTime ExpiresAtUtc, string? Customer, string? Phone, string? Movie, DateTime? StartsAtUtc, decimal Amount,
        string State, string? GatewayReference, bool Cancelled);

    private sealed record ReviewRow(Guid AttemptId, string Channel, string OrderCode, decimal Amount, string State,
        string? GatewayReference, DateTime ExpiresAtUtc, string? Customer, string? Phone, string? Movie, string? Room,
        DateTime? StartsAtUtc);

    public async Task ResolveAsync(Guid attemptId, int actor, VnpayReviewResolution input, CancellationToken ct)
    {
        string reference = input.Reference?.Trim() ?? "";
        string note = input.Note?.Trim() ?? "";
        if (PaymentReviewRules.ReferenceError(input.Refunded, reference) is { } referenceError)
            throw BusinessRuleException.Invalid("review_evidence_required", referenceError);
        if (PaymentReviewRules.NoteError(note) is { } noteError)
            throw BusinessRuleException.Invalid("review_note_required", noteError);

        var now = DateTime.UtcNow;
        string state = input.Refunded ? "Resolved" : "Failed";
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Hai người cùng ghi một mã thì người sau phải thấy nhật ký của người trước.
        if (input.Refunded)
            await PosSeatHoldService.LockResourceAsync(db, "Cinema.VnpayReconciliation", ct);
        int updated = await db.WebVnpayPayments.Where(p => p.AttemptId == attemptId &&
                (p.State == "Review" || p.State == "Waiting" && p.ExpiresAtUtc <= now))
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.State, state), ct);
        if (updated == 0)
            updated = await db.PosVnpayPayments.Where(p => p.AttemptId == attemptId &&
                    (p.State == "Review" || p.State == "Waiting" && p.ExpiresAtUtc <= now))
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.State, state), ct);
        if (updated == 0)
            throw new BusinessRuleException("review_changed", "Giao dịch không còn chờ đối soát. Tải lại danh sách.");
        if (input.Refunded && await RefundReferenceUsedAsync(reference, ct))
            throw new BusinessRuleException("reference_used", "Mã giao dịch hoàn này đã được ghi cho một đơn khác.");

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

    /// <summary>Mã hoàn khi đối soát chỉ nằm trong nhật ký, còn mã hoàn của yêu cầu hoàn vé nằm ở RefundRequests.</summary>
    private async Task<bool> RefundReferenceUsedAsync(string reference, CancellationToken ct) =>
        await db.RefundRequests.AnyAsync(r => r.BankRefundReference == reference, ct) ||
        await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS [Value] FROM dbo.AuditLogs
            WHERE ActionCode = 'VnpayReconciled' AND EntityType = 'VnpayPayment'
              AND JSON_VALUE(DetailsJson, '$.Refunded') = 'true'
              AND JSON_VALUE(DetailsJson, '$.Reference') = {reference}
            """).SingleAsync(ct) > 0;
}
