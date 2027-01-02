using System.Globalization;
using System.Net;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;
using static Cinema.Shared.DTOs.PosRefundStatus;
using static Cinema.Shared.DTOs.PosTicketScanStatus;

namespace Cinema.BLL.Services;

/// <summary>
/// Xếp hàng email cho khách. Nơi gọi chỉ gọi sau khi đã lưu xong giao dịch, và không bao giờ nhận lỗi từ việc gửi email.
/// </summary>
public interface ITicketMailQueue
{
    void TicketsIssued(int orderId);
    void TicketsCheckedIn(IReadOnlyCollection<long> scanIds);
    void MemberRegistered(string email, string memberCode, string fullName);
    void RefundUpdated(string status, IReadOnlyCollection<RefundMailLine> refunds);
    void ShowtimeCancelled(IReadOnlyCollection<int> orderIds, string reason);
}

/// <param name="QrPayload">Mã QR đặt trong thư tại vị trí <c>cid:ticket-qr</c>, hoặc null nếu thư không có mã.</param>
public sealed record TicketMail(string Recipient, string Subject, string HtmlBody, string? QrPayload = null);

public sealed record RefundMailLine(int OrderId, string RequestCode, decimal Amount, decimal Fee,
    string? RejectionReason, bool IsPartialPayout)
{
    internal static RefundMailLine From(RefundRequest refund) => new(refund.OrderId, refund.RequestCode,
        refund.RefundAmount ?? refund.PaidOrderAmount - refund.RefundFee - refund.PriorPaidAmount,
        refund.RefundFee, refund.Status == Rejected ? refund.ReviewNote : null, refund.IsRecordedInstallment);
}

/// <summary>Soạn email cho khách về vé, hoàn tiền và đăng ký thành viên tại quầy.</summary>
public sealed class TicketMailService(CinemaDbContext db, CustomerSettingsService settingsService)
{
    public async Task<IReadOnlyList<TicketMail>> TicketsCheckedInAsync(IReadOnlyCollection<long> scanIds, CancellationToken ct)
    {
        var checkedIn = await db.TicketScanLogs.AsNoTracking()
            .Where(log => scanIds.Contains(log.TicketScanLogId) && log.ResultCode == Admitted &&
                log.TicketId != null && log.Ticket.CheckedInAtUtc != null && log.Ticket.OrderNavigation.MemberId != null)
            .OrderBy(log => log.Ticket.SeatCodeAtSale)
            .Select(log => new
            {
                log.Ticket.OrderId, log.Ticket.OrderNavigation.OrderCode, log.Ticket.TicketCode, log.Ticket.SeatCodeAtSale,
                log.Ticket.OrderNavigation.Member.FullName,
                AccountEmail = log.Ticket.OrderNavigation.Member.UserAccount.Email,
                MemberEmail = log.Ticket.OrderNavigation.Member.Email,
                Movie = log.GateShowtime.Movie.Title, Room = log.GateShowtime.Auditorium.AuditoriumName,
                log.GateShowtime.StartsAtUtc
            }).ToListAsync(ct);
        var recipients = checkedIn.Select(ticket => (Ticket: ticket, Email: Recipient(ticket.AccountEmail, ticket.MemberEmail)))
            .Where(row => row.Email is not null)
            .GroupBy(row => (row.Ticket.OrderId, row.Email)).ToArray();
        if (recipients.Length == 0)
            return [];

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        return recipients.Select(group =>
        {
            var first = group.First().Ticket;
            string heading = group.Count() == 1 ? "Vé đã được sử dụng" : $"{group.Count()} vé đã được sử dụng";
            string seats = string.Concat(group.Select(row =>
                $"<li>Ghế {Html(row.Ticket.SeatCodeAtSale)} · Mã vé {Html(row.Ticket.TicketCode)}</li>"));
            string body = $"""
                <p>Chào {Html(first.FullName)}, nhân viên đã xác nhận các vé sau qua cổng trong lượt này.</p>
                {Table(("Mã đơn", first.OrderCode), ("Phim", first.Movie), ("Suất chiếu", Time(first.StartsAtUtc)), ("Phòng", first.Room))}
                <ul>{seats}</ul>
                """;
            return new TicketMail(group.Key.Email!, heading, Layout(heading, body, settings));
        }).ToArray();
    }

    public async Task<TicketMail> MemberRegistrationAsync(string email, string memberCode, string fullName, CancellationToken ct)
    {
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        const string heading = "Đăng ký thành viên thành công";
        string body = $"""
            <p>Chào {Html(fullName)}, hồ sơ thành viên của bạn đã được đăng ký thành công tại quầy.</p>
            {Table(("Mã thành viên", memberCode), ("Điểm chào mừng", FormatPoints(PosMemberPolicy.WelcomePoints)))}
            <p>Đọc mã thành viên hoặc số điện thoại đã đăng ký khi mua vé tại quầy để tích điểm.</p>
            """;
        return new(email, heading, Layout(heading, body, settings));
    }

    public async Task<IReadOnlyList<TicketMail>> RefundUpdatedAsync(string status, IReadOnlyCollection<RefundMailLine> refunds,
        CancellationToken ct)
    {
        string heading = status switch
        {
            Approved => "Yêu cầu hoàn tiền đã được duyệt",
            Rejected => "Yêu cầu hoàn tiền bị từ chối",
            Refunded when refunds.All(refund => refund.IsPartialPayout) => "Đã ghi nhận một phần tiền hoàn",
            Refunded when refunds.Any(refund => refund.Amount > 0) => "Xác nhận đã hoàn tiền",
            Refunded => "Xác nhận đã xử lý khoản hoàn",
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
        var orderIds = refunds.Select(refund => refund.OrderId).Distinct().ToArray();
        var orders = await db.Orders.AsNoTracking().Where(order => orderIds.Contains(order.OrderId) && order.MemberId != null)
            .Select(order => new
            {
                order.OrderId, order.OrderCode, order.PaymentMethod, order.Member.FullName,
                AccountEmail = order.Member.UserAccount.Email, MemberEmail = order.Member.Email
            }).ToDictionaryAsync(order => order.OrderId, ct);
        var recipients = refunds.Where(refund => orders.ContainsKey(refund.OrderId))
            .Select(refund => (Refund: refund, Order: orders[refund.OrderId]))
            .Select(row => (row.Refund, row.Order, Email: Recipient(row.Order.AccountEmail, row.Order.MemberEmail)))
            .Where(row => row.Email is not null)
            .GroupBy(row => row.Email!, StringComparer.OrdinalIgnoreCase).ToArray();
        if (recipients.Length == 0)
            return [];

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        return recipients.Select(group =>
        {
            string details = string.Concat(group.Select(row => Table(
                ("Mã hóa đơn", row.Order.OrderCode),
                ("Mã yêu cầu", row.Refund.RequestCode),
                ("Số tiền được duyệt", status == Approved ? Money(row.Refund.Amount) : null),
                ("Phí hoàn vé", status == Approved && row.Refund.Fee > 0 ? Money(row.Refund.Fee) : null),
                ("Lý do từ chối", status == Rejected ? row.Refund.RejectionReason : null),
                ("Số tiền đã hoàn", status == Refunded ? Money(row.Refund.Amount) : null),
                ("Thông tin hoàn tiền", RefundMailNote(status, row.Refund, row.Order.PaymentMethod)))));
            string body = $"<p>Chào {Html(group.First().Order.FullName)}, đây là cập nhật về yêu cầu hoàn tiền của bạn.</p>{details}";
            return new TicketMail(group.Key, heading, Layout(heading, body, settings));
        }).ToArray();
    }

    private static string? RefundMailNote(string status, RefundMailLine refund, string? paymentMethod) => status switch
    {
        Approved when refund.Amount <= 0 => "Đơn này không có tiền phải hoàn.",
        Approved when paymentMethod == "Cash" => "Vui lòng mang mã hóa đơn đến quầy để nhận tiền.",
        Approved => "Rạp sẽ hoàn tiền qua chuyển khoản.",
        Refunded when refund.IsPartialPayout => "Rạp đã ghi nhận khoản đã chi. Phần còn lại đang được xử lý.",
        Refunded when refund.Amount <= 0 => "Yêu cầu đã được xử lý. Đơn này không có tiền phải hoàn.",
        Refunded when paymentMethod == "Cash" => "Rạp đã ghi nhận hoàn bằng tiền mặt tại quầy.",
        Refunded => "Rạp đã ghi nhận hoàn qua chuyển khoản.",
        _ => null
    };

    /// <summary>Email vé của một đơn, hoặc null khi khách không có email hay đơn không còn vé.</summary>
    public async Task<TicketMail?> TicketsAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Where(o => o.OrderId == orderId && o.Status == "Paid" && o.ShowtimeId != null)
            .Select(o => new
            {
                o.OrderCode,
                o.SalesChannel,
                Total = o.TotalAmount ?? (o.Subtotal - o.RewardDiscount),
                AccountEmail = o.Member.UserAccount.Email, MemberEmail = o.Member.Email, o.Member.FullName,
                Movie = o.Showtime.Movie.Title, o.Showtime.Movie.AgeRating, o.Showtime.FormatCode, o.Showtime.StartsAtUtc,
                Room = o.Showtime.Auditorium.AuditoriumName,
                Tickets = db.Tickets.Where(t => t.OrderId == o.OrderId && t.CancelledAtUtc == null)
                    .OrderBy(t => t.SeatCodeAtSale).Select(t => new { t.TicketCode, t.QrToken, t.SeatCodeAtSale }).ToList(),
                Points = o.PointTransactions.Where(p => p.EntryType == "Earn" || p.EntryType == "Redeem")
                    .Select(p => new { p.EntryType, p.TierPointsDelta, p.SpendablePointsDelta }).ToList(),
                Products = o.OrderProducts.Select(line => new { line.ProductNameAtSale, line.Quantity }).ToList()
            }).SingleOrDefaultAsync(ct);
        if (order is null || order.Tickets.Count == 0 || Recipient(order.AccountEmail, order.MemberEmail) is not { } recipient)
            return null;

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        bool isPosSale = order.SalesChannel == "POS";
        var earned = order.Points.SingleOrDefault(p => p.EntryType == "Earn");
        long spent = -(order.Points.SingleOrDefault(p => p.EntryType == "Redeem")?.SpendablePointsDelta ?? 0);
        string body = $"""
            <p style="margin:0 0 16px;font-size:14px;line-height:1.6;">Chào {Html(order.FullName)}, bạn đã mua vé thành công. Hãy đưa mã QR này cho nhân viên quét tại cổng soát vé.</p>
            <div style="text-align:center;margin-bottom:16px;">
                <img src="cid:ticket-qr" alt="Mã QR vé" width="200" height="200" style="display:inline-block;" />
                <div style="font-size:16px;font-weight:700;">{Html(order.Tickets[0].TicketCode)}</div>
            </div>
            {Table(
                ("Phim", $"{order.Movie} ({order.FormatCode}{(string.IsNullOrWhiteSpace(order.AgeRating) ? "" : $", {order.AgeRating}")})"),
                ("Suất chiếu", Time(order.StartsAtUtc)),
                ("Phòng", order.Room),
                ("Ghế", string.Join(", ", order.Tickets.Select(t => t.SeatCodeAtSale))),
                ("Bắp nước", string.Join(", ", order.Products.Select(p => $"{p.ProductNameAtSale} ×{p.Quantity}"))),
                ("Tổng tiền", Money(order.Total)),
                ("Điểm khả dụng cộng thêm", isPosSale ? FormatPoints(earned?.SpendablePointsDelta ?? 0) : null),
                ("Điểm nâng hạng cộng thêm", isPosSale ? FormatPoints(earned?.TierPointsDelta ?? 0) : null),
                ("Điểm đã dùng", isPosSale && spent > 0 ? FormatPoints(spent) : null),
                ("Mã đơn", order.OrderCode))}
            <p style="margin:0;font-size:13px;line-height:1.6;color:#4b5563;">Không chia sẻ mã QR cho người khác. Bạn cũng xem lại vé được ở mục Tra Cứu Vé trên web bằng mã {Html(order.Tickets[0].TicketCode)}.</p>
            """;
        return new(recipient, $"Vé xem phim {order.Movie} — {Time(order.StartsAtUtc)}", Layout("Vé điện tử của bạn", body, settings),
            OrderTicketQr.Create(order.Tickets.Select(t => t.QrToken)));
    }

    /// <summary>Mỗi khách một email cho suất bị hủy, gộp mọi hóa đơn của khách ở suất đó.</summary>
    public async Task<IReadOnlyList<TicketMail>> CancelledAsync(IReadOnlyCollection<int> orderIds, string reason, CancellationToken ct)
    {
        var orders = await db.Orders.AsNoTracking().Where(o => orderIds.Contains(o.OrderId) && o.MemberId != null)
            .OrderBy(o => o.OrderId)
            .Select(o => new
            {
                o.OrderCode, o.PaymentMethod,
                AccountEmail = o.Member.UserAccount.Email, MemberEmail = o.Member.Email, o.Member.FullName,
                Movie = o.Showtime.Movie.Title, o.Showtime.StartsAtUtc, Room = o.Showtime.Auditorium.AuditoriumName,
                Seats = db.Tickets.Where(t => t.OrderId == o.OrderId && t.CancelledAtUtc == null)
                    .OrderBy(t => t.SeatCodeAtSale).Select(t => t.SeatCodeAtSale).ToList(),
                Refunds = o.RefundRequests.ToList()
            }).ToListAsync(ct);
        if (orders.Count == 0)
            return [];

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        return orders.Select(order => (Order: order, Recipient: Recipient(order.AccountEmail, order.MemberEmail)))
            .Where(x => x.Recipient is not null)
            .GroupBy(x => x.Recipient!, x => x.Order, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var first = group.First();
                string refunds = string.Concat(group.Select(order => $"""
                    <div style="padding:12px 14px;border-radius:10px;background:#f5f3ff;margin-bottom:10px;font-size:14px;line-height:1.6;">
                        <strong>Đơn {Html(order.OrderCode)}</strong> · {(order.Seats.Count > 0 ? $"Ghế {Html(string.Join(", ", order.Seats))}" : "Bắp nước")}<br />
                        {Html(RefundPolicy.CustomerNote(order.OrderCode, order.PaymentMethod, order.Refunds) ?? "Rạp sẽ hoàn lại toàn bộ tiền cho bạn.")}
                    </div>
                    """));
                string body = $"""
                    <p style="margin:0 0 16px;font-size:14px;line-height:1.6;">Chào {Html(first.FullName)}, rạp rất tiếc phải hủy suất chiếu bạn đã mua vé. Bạn không cần gửi yêu cầu hoàn tiền.</p>
                    {Table(("Phim", first.Movie), ("Suất chiếu", Time(first.StartsAtUtc)), ("Phòng", first.Room), ("Lý do", reason))}
                    {refunds}
                    <p style="margin:6px 0 0;font-size:13px;line-height:1.6;color:#4b5563;">Theo dõi khoản hoàn ở mục Vé Của Tôi hoặc Tra Cứu Vé trên web.</p>
                    """;
                return new TicketMail(group.Key, $"Suất chiếu {first.Movie} — {Time(first.StartsAtUtc)} đã bị hủy",
                    Layout("Suất chiếu đã bị hủy", body, settings));
            }).ToArray();
    }

    // Hồ sơ tạo từ Facebook không có email thì đang mang email giữ chỗ, gửi tới đó không ai nhận.
    private static string? Recipient(string? accountEmail, string? memberEmail) =>
        new[] { accountEmail?.Trim(), memberEmail?.Trim() }.FirstOrDefault(CustomerAuthService.CanReceiveMail);

    private static string Html(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    private static string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";

    private static string FormatPoints(long value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " điểm";

    private static string Time(DateTime utc) =>
        new DateTimeOffset(utc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);

    private static string Table(params (string Label, string? Value)[] rows) =>
        "<table style=\"width:100%;border-collapse:collapse;margin-bottom:16px;font-size:14px;\">" +
        string.Concat(rows.Where(row => !string.IsNullOrWhiteSpace(row.Value)).Select(row =>
            $"<tr><td style=\"padding:6px 12px 6px 0;color:#6b7280;white-space:nowrap;vertical-align:top;\">{row.Label}</td>" +
            $"<td style=\"padding:6px 0;font-weight:600;\">{Html(row.Value)}</td></tr>")) + "</table>";

    private static string Layout(string heading, string body, CustomerCinemaSettingsDto settings) => $"""
        <div style="font-family:'Segoe UI',Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;border:1px solid #e5e7eb;border-radius:16px;background:#ffffff;color:#111827;">
            <div style="font-size:13px;font-weight:700;color:#7c3aed;margin-bottom:8px;">{Html(settings.CinemaName)}</div>
            <h2 style="margin:0 0 12px;font-size:20px;">{heading}</h2>
            {body}
            <p style="margin:16px 0 0;font-size:12px;color:#6b7280;">{Html(settings.Address)} · Hotline {Html(settings.Hotline)}</p>
        </div>
        """;
}
