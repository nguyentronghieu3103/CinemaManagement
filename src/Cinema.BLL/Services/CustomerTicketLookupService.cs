using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed record CustomerLookupTicketDto(
    int OrderId,
    string OrderCode,
    string Code,
    Guid QrToken,
    string Movie,
    string Format,
    string Age,
    string Room,
    string Time,
    string Date,
    string[] Seats,
    IReadOnlyList<CustomerTicketComboDto> Combos,
    decimal Total,
    string Status,
    string? RefundRequestCode,
    decimal RefundFee,
    decimal RefundNetAmount,
    bool CanAddCombo,
    bool CanRequestRefund,
    int RefundCutoffMinutes = 60,
    string? QrPayload = null,
    IReadOnlyList<CustomerAddOnDto>? AddOns = null,
    string? DisruptionReason = null,
    string? RefundNote = null,
    bool CanWithdrawRefund = false);

public sealed record CustomerAddOnDto(int OrderId, string OrderCode, decimal Total,
    IReadOnlyList<CustomerTicketComboDto> Products, string Status, bool CanRequestRefund,
    string? RefundNote = null, bool CanWithdrawRefund = false);

public sealed record CustomerAddComboRequest(
    int OrderId,
    IReadOnlyList<CustomerComboChoiceDto> Combos);

public sealed record CustomerRefundRequestDto(
    int OrderId,
    string? Reason,
    decimal? ExpectedAmount = null);

public sealed record CustomerLookupResult<T>(
    bool Ok,
    string? Error = null,
    T? Data = default,
    bool Forbidden = false,
    PosVnpayCheckout? Payment = null);

public sealed class CustomerTicketLookupService(
    CinemaDbContext db,
    PosConcessionService posConcessions,
    CustomerSettingsService settingsService)
{
    private sealed record QuotedAddOn(int ProductId, decimal UnitPrice, int Quantity);

    public async Task<CustomerLookupTicketDto?> LookupAsync(string query, int? actorUserId, CancellationToken ct = default)
    {
        string raw = (query ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw)) return null;

        string cleanedPhone = Regex.Replace(raw, @"[\s.\-]", string.Empty);
        int? orderId = null;

        // 1. Match by TicketCode
        orderId = await db.Tickets.AsNoTracking()
            .Where(t => t.TicketCode == raw)
            .Select(t => (int?)t.OrderId)
            .FirstOrDefaultAsync(ct);

        // 2. Match by OrderCode
        if (orderId is null)
        {
            orderId = await db.Orders.AsNoTracking()
                .Where(o => o.OrderCode == raw && o.ShowtimeId != null)
                .Select(o => (int?)o.OrderId)
                .FirstOrDefaultAsync(ct);
        }

        // 3. Match latest paid order by Member Phone
        if (orderId is null && actorUserId is int owner && cleanedPhone.Length >= 9)
        {
            orderId = await db.Orders.AsNoTracking()
                .Where(o => o.Member != null && o.Member.UserAccountId == owner && o.Member.Phone == cleanedPhone &&
                    o.ShowtimeId != null && (o.Status == "Paid" || o.Status == "Refunded"))
                .OrderByDescending(o => o.CreatedAtUtc)
                .Select(o => (int?)o.OrderId)
                .FirstOrDefaultAsync(ct);
        }

        if (orderId is null) return null;
        var parentId = await db.WebVnpayPayments.Where(p => p.AddOnOrderId == orderId && p.State == "Paid")
            .Select(p => (int?)p.OrderId).SingleOrDefaultAsync(ct);
        return await LoadOrderTicketAsync(parentId ?? orderId.Value, ct);
    }

    public async Task<IReadOnlyList<CustomerComboProductDto>> GetAvailableCombosAsync(CancellationToken ct = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        var items = await posConcessions.Catalog(nowUtc, SaleChannel.Web).ToListAsync(ct);
        var meta = await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .ToDictionaryAsync(p => p.ProductId, ct);

        return items
            .Where(c => c.AvailableQuantity > 0)
            .Select(c =>
            {
                meta.TryGetValue(c.ProductId, out var m);
                return new CustomerComboProductDto(
                    c.ProductId,
                    m?.ProductCode ?? $"FNB-{c.ProductId}",
                    c.Name,
                    m?.CategoryCode ?? "Combo",
                    m?.Description ?? "Bắp nước chuẩn rạp Storyline Cinema",
                    string.IsNullOrWhiteSpace(c.ImageUrl) ? "/images/concessions/demo/combo.jpg" : c.ImageUrl,
                    c.Price,
                    m?.ListPrice ?? c.Price,
                    c.AvailableQuantity);
            })
            .OrderByDescending(c => c.Category == "Combo")
            .ThenBy(c => c.ProductId)
            .ToArray();
    }

    public async Task<CustomerLookupResult<CustomerLookupTicketDto>> AddCombosToOrderAsync(
        CustomerAddComboRequest req,
        int actorUserId, bool gatewayEnabled, CancellationToken ct = default) =>
        await ProcessAddOnAsync(req, actorUserId, gatewayEnabled, null, ct);

    internal Task<CustomerLookupResult<CustomerLookupTicketDto>> CompleteAddOnAsync(
        CustomerAddComboRequest req, int actorUserId, PosVnpayNotification notification, CancellationToken ct) =>
        ProcessAddOnAsync(req, actorUserId, true, notification, ct);

    private async Task<CustomerLookupResult<CustomerLookupTicketDto>> ProcessAddOnAsync(
        CustomerAddComboRequest req, int actorUserId, bool gatewayEnabled, PosVnpayNotification? notification, CancellationToken ct)
    {
        var choices = (req.Combos ?? [])
            .Where(c => c is not null && c.ProductId > 0 && c.Quantity > 0)
            .GroupBy(c => c.ProductId)
            .Select(g => new CustomerComboChoiceDto(g.Key, (int)Math.Min(10, g.Sum(x => (long)x.Quantity))))
            .ToArray();

        if (req.OrderId <= 0 || choices.Length == 0)
            return new(false, "Vui lòng chọn ít nhất 1 combo bắp nước.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await PosOrderService.LockRefundAsync(db, req.OrderId, ct);
            await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);

            var order = await db.Orders
                .Include(o => o.OrderProducts)
                .Include(o => o.Member)
                .FirstOrDefaultAsync(o => o.OrderId == req.OrderId && o.ShowtimeId != null, ct);

            if (order is null)
                return new(false, "Không tìm thấy đơn vé.");
            bool isOwner = order.CreatedByUserId == actorUserId ||
                           (order.Member is not null && order.Member.UserAccountId == actorUserId);
            if (!isOwner)
                return new(false, "Bạn không có quyền mua thêm bắp nước cho đơn vé của người khác.", Forbidden: true);
            if (order.Status != "Paid" || order.PaymentNeedsReview || order.Member is null ||
                !await db.Tickets.AnyAsync(t => t.OrderId == order.OrderId && t.CancelledAtUtc == null, ct))
                return new(false, "Chỉ có thể mua thêm bắp nước cho đơn có vé còn hiệu lực và gắn với hội viên.");
            var nowUtc = DateTime.UtcNow;
            DateTime? start = await db.Showtimes.Where(s => s.ShowtimeId == order.ShowtimeId && s.SalesStatus != "Cancelled")
                .Select(s => (DateTime?)s.StartsAtUtc).SingleOrDefaultAsync(ct);
            if (start is not DateTime startsAt || startsAt <= nowUtc)
                return new(false, "Suất chiếu đã bắt đầu hoặc đã hủy.");
            var attempt = notification is null
                ? await db.WebVnpayPayments.Where(p => p.OrderId == order.OrderId && p.Purpose == "AddOn" &&
                    p.State == "Waiting" && p.ExpiresAtUtc > nowUtc).OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(ct)
                : await db.WebVnpayPayments.SingleOrDefaultAsync(p => p.AttemptId == notification.AttemptId &&
                    p.OrderId == order.OrderId && p.Purpose == "AddOn", ct);
            if (notification is not null && attempt?.State == "Paid")
                return new(true, null);
            string requestJson = JsonSerializer.Serialize(req with { Combos = choices.OrderBy(c => c.ProductId).ToArray() });
            if (notification is null && attempt is not null)
                return attempt.RequestJson == requestJson
                    ? new(true, null, Payment: WebPaymentService.Checkout(attempt, order.OrderCode))
                    : new(false, "Đơn đang có giao dịch bắp nước chờ xác nhận. Hãy kiểm tra giao dịch hiện tại.");

            bool anyCheckedIn = await db.Tickets.AsNoTracking()
                .AnyAsync(t => t.OrderId == order.OrderId && t.CheckedInAtUtc != null, ct);
            if (anyCheckedIn)
                return new(false, "Vé đã vào rạp, không thể gắn thêm combo trực tuyến.");

            bool hasRefund = await db.RefundRequests.AsNoTracking()
                .AnyAsync(r => r.OrderId == order.OrderId && (r.Status == "Pending" || r.Status == "Approved" || r.Status == "Refunded"), ct);
            if (hasRefund)
                return new(false, "Đơn vé đang chờ hoàn tiền, không thể mua thêm bắp nước.");

            int[] prodIds = choices.Select(c => c.ProductId).ToArray();
            var catalog = await posConcessions.Catalog(nowUtc,
                    notification is null ? SaleChannel.Web : SaleChannel.Any, prodIds, notification?.AttemptId).ToDictionaryAsync(p => p.ProductId, ct);
            // Khách trả đúng giá đã báo, dù rạp đổi giá trong lúc khách đang ở trang VNPAY.
            var quotedPrices = notification is null || attempt is null ? null
                : JsonSerializer.Deserialize<QuotedAddOn[]>(attempt.QuoteJson)?.ToDictionary(line => line.ProductId, line => line.UnitPrice);
            var lines = new List<OrderProduct>();
            foreach (var choice in choices)
            {
                if (!catalog.TryGetValue(choice.ProductId, out var prod) || choice.Quantity > prod.AvailableQuantity)
                    return new(false, "Một số bắp nước đã hết hàng hoặc không đủ số lượng.");
                lines.Add(new OrderProduct
                {
                    ProductId = prod.ProductId, ProductNameAtSale = prod.Name,
                    UnitPrice = quotedPrices is null ? prod.Price : quotedPrices.GetValueOrDefault(prod.ProductId), Quantity = choice.Quantity
                });
            }

            decimal amount = lines.Sum(line => line.UnitPrice * line.Quantity);
            string quote = JsonSerializer.Serialize(lines.OrderBy(line => line.ProductId)
                .Select(line => new QuotedAddOn(line.ProductId, line.UnitPrice, line.Quantity)));
            if (notification is null)
            {
                if (!gatewayEnabled)
                    return new(false, "Thanh toán trực tuyến cần cổng VNPAY được cấu hình.");
                if (amount is < 5_000m or > 9_999_999_999m)
                    return new(false, "Số tiền nằm ngoài mức hỗ trợ của VNPAY.");
                var expires = nowUtc.AddMinutes(10);
                attempt = WebPaymentService.NewAttempt(order.OrderId, "AddOn", amount,
                    expires < startsAt ? expires : startsAt, requestJson, quote, nowUtc);
                WebPaymentService.Reserve(db, attempt, lines);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return new(true, null, Payment: WebPaymentService.Checkout(attempt, order.OrderCode));
            }

            if (attempt is null || attempt.State != "Waiting" || attempt.ExpiresAtUtc <= nowUtc ||
                attempt.Amount != amount || attempt.QuoteJson != quote || notification.AmountInMinorUnits != amount * 100 ||
                string.IsNullOrWhiteSpace(notification.TransactionNo))
                return new(false, "Giao dịch không khớp với bắp nước đã báo giá. Cần đối soát.");

            var bankReference = $"VNPAY-SBX-{notification.TransactionNo}";
            if (await db.Orders.AnyAsync(o => o.BankReference == bankReference, ct))
                return new(false, "Mã giao dịch đã được ghi nhận. Cần đối soát.");
            var addOn = new Order
            {
                OrderCode = $"FNB-{Guid.NewGuid():N}"[..24].ToUpperInvariant(),
                ShowtimeId = order.ShowtimeId,
                MemberId = order.MemberId,
                CreatedByUserId = actorUserId,
                SalesChannel = "Web",
                Status = "Paid",
                Subtotal = amount,
                CreatedAtUtc = attempt.CreatedAtUtc,
                PaidAtUtc = nowUtc,
                PaymentMethod = "VNPAY",
                BankReference = bankReference
            };
            foreach (var line in lines)
                addOn.OrderProducts.Add(line);
            db.Orders.Add(addOn);
            await db.SaveChangesAsync(ct);

            attempt.State = "Paid";
            attempt.GatewayReference = notification.TransactionNo;
            attempt.AddOnOrderId = addOn.OrderId;
            db.StockMovements.AddRange(lines.Select(line => new StockMovement
            {
                ProductId = line.ProductId,
                OrderProductId = line.OrderProductId,
                MovementType = "Sale",
                QuantityDelta = -line.Quantity,
                CreatedByUserId = actorUserId,
                CreatedAtUtc = nowUtc
            }));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return new(true, null);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<CustomerLookupResult<CustomerLookupTicketDto>> RequestRefundAsync(
        CustomerRefundRequestDto req,
        int actorUserId,
        CancellationToken ct = default)
    {
        if (req.OrderId <= 0)
            return new(false, "Mã đơn vé không hợp lệ.");

        string reason = string.IsNullOrWhiteSpace(req.Reason)
            ? "Khách hàng yêu cầu hoàn tiền trực tuyến"
            : req.Reason.Trim();
        if (reason.Length > 400)
            return new(false, "Lý do hoàn tiền tối đa 400 ký tự.");

        // Hoàn vé thì bắp nước mua thêm chưa giao được gửi kèm. Chỉ hoàn bắp nước thì không kéo theo vé.
        var (ticketOrderId, orderIds) = await RefundPolicy.TogetherAsync(db, req.OrderId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            foreach (int id in orderIds)
                await PosOrderService.LockRefundAsync(db, id, ct);
            var order = await db.Orders
                .Include(o => o.Showtime)
                .Include(o => o.Member)
                .FirstOrDefaultAsync(o => o.OrderId == req.OrderId && o.ShowtimeId != null, ct);

            if (order is null || order.Showtime is null)
                return new(false, "Không tìm thấy đơn vé.");
            bool isOwner = order.CreatedByUserId == actorUserId ||
                           (order.Member is not null && order.Member.UserAccountId == actorUserId);
            if (!isOwner)
                return new(false, "Bạn không có quyền gửi yêu cầu hoàn vé cho đơn của người khác.", Forbidden: true);
            if (order.Status != "Paid" || order.PaymentNeedsReview)
                return new(false, "Đơn vé chưa được xác minh thanh toán để hoàn tiền.");
            if (order.Showtime.SalesStatus == "Cancelled")
                return new(false, "Suất chiếu đã hủy. Rạp sẽ xử lý hoàn theo luồng sự cố.");

            var settings = await settingsService.GetEffectiveSettingsAsync(ct);
            DateTime nowUtc = DateTime.UtcNow;
            if (order.Showtime.StartsAtUtc <= nowUtc.AddMinutes(settings.RefundCutoffMinutes))
                return new(false, $"Chỉ hỗ trợ yêu cầu hoàn vé trước giờ chiếu tối thiểu {settings.RefundCutoffMinutes} phút.");

            var ticketList = await db.Tickets.AsNoTracking()
                .Where(t => t.OrderId == order.OrderId)
                .Select(t => new { t.CheckedInAtUtc, t.CancelledAtUtc })
                .ToListAsync(ct);
            if (ticketList.Count == 0 && ticketOrderId == order.OrderId)
                return new(false, "Không tìm thấy vé hoặc giao dịch bắp nước hợp lệ.");
            if (ticketList.Any(t => t.CheckedInAtUtc != null || t.CancelledAtUtc != null))
                return new(false, "Vé đã được soát vào rạp hoặc đã hủy.");
            if (await db.OrderProducts.AnyAsync(line => line.OrderId == order.OrderId && line.FulfilledAtUtc != null, ct))
                return new(false, "Bắp nước đã được giao, không thể hoàn tiền.");

            bool existingPending = await db.RefundRequests.AsNoTracking()
                .AnyAsync(r => r.OrderId == order.OrderId && (r.Status == "Pending" || r.Status == "Approved" || r.Status == "Refunded"), ct);
            if (existingPending)
                return new(false, "Đơn vé này đã có yêu cầu hoàn tiền trước đó.");

            decimal paidAmount = Math.Max(0, order.TotalAmount ?? (order.Subtotal - order.RewardDiscount));
            int activeTickets = ticketList.Count(t => t.CancelledAtUtc == null);
            decimal fee = RefundPolicy.Fee(paidAmount, activeTickets, settings.FixedRefundFee);

            var items = new List<(int OrderId, decimal Paid, decimal Fee)> { (order.OrderId, paidAmount, fee) };
            if (ticketOrderId == order.OrderId)
            {
                var addOns = await db.Orders.AsNoTracking().Where(o => orderIds.Contains(o.OrderId) && o.OrderId != ticketOrderId &&
                        o.Status == "Paid" && !o.PaymentNeedsReview && !o.OrderProducts.Any(line => line.FulfilledAtUtc != null) &&
                        !o.RefundRequests.Any(r => r.Status == "Pending" || r.Status == "Approved" || r.Status == "Refunded"))
                    .Select(o => new { o.OrderId, Paid = o.TotalAmount ?? o.Subtotal }).ToListAsync(ct);
                items.AddRange(addOns.Select(o => (o.OrderId, o.Paid, 0m)));
            }
            if (req.ExpectedAmount is { } expected && expected != items.Sum(item => item.Paid - item.Fee))
                return new(false, "Số tiền hoàn vừa thay đổi. Hãy tra cứu lại vé để xem số mới trước khi gửi.");

            db.RefundRequests.AddRange(items.Select(item => new RefundRequest
            {
                RequestCode = $"RF-{Guid.NewGuid():N}"[..18].ToUpperInvariant(),
                OrderId = item.OrderId,
                RequestedByUserId = actorUserId,
                RequestedAtUtc = nowUtc,
                Reason = reason,
                RequestNote = item.OrderId == order.OrderId ? "Gửi từ trang Tra Cứu Vé Web Khách Hàng"
                    : $"Bắp nước mua thêm, hoàn cùng vé của đơn {order.OrderCode}",
                Status = "Pending",
                PaidOrderAmount = item.Paid,
                RefundFee = item.Fee
            }));

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var updated = await LoadOrderTicketAsync(ticketOrderId, ct);
            return new(true, null, updated);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    /// <summary>Khách rút yêu cầu còn chờ duyệt. Vé dùng lại được ngay, bắp nước gửi kèm cũng được rút.</summary>
    public async Task<CustomerLookupResult<CustomerLookupTicketDto>> WithdrawRefundAsync(int orderId, int actorUserId, CancellationToken ct)
    {
        var (ticketOrderId, orderIds) = await RefundPolicy.TogetherAsync(db, orderId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (int id in orderIds)
            await PosOrderService.LockRefundAsync(db, id, ct);
        var order = await db.Orders.AsNoTracking().Where(o => o.OrderId == orderId)
            .Select(o => new { o.SalesChannel, IsOwner = o.CreatedByUserId == actorUserId || o.Member.UserAccountId == actorUserId })
            .SingleOrDefaultAsync(ct);
        if (order is null)
            return new(false, "Không tìm thấy đơn vé.");
        if (!order.IsOwner)
            return new(false, "Bạn không có quyền rút yêu cầu hoàn vé của người khác.", Forbidden: true);
        var request = await db.RefundRequests.SingleOrDefaultAsync(r => r.OrderId == orderId && r.Status == "Pending", ct);
        if (request is null)
            return new(false, "Yêu cầu đã được duyệt hoặc không còn chờ duyệt nên không rút được.");
        if (!CanWithdraw(request, order.SalesChannel))
            return new(false, "Khoản hoàn này do rạp gây ra nên không cần rút. Bạn sẽ được hoàn đủ tiền.");

        foreach (var item in await RefundPolicy.GroupAsync(db, request, ticketOrderId, orderIds, ct))
        {
            item.Status = "Expired";
            item.ReviewNote = RefundPolicy.WithdrawnNote;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(true, null, await LoadOrderTicketAsync(ticketOrderId, ct));
    }

    private static bool CanWithdraw(RefundRequest? request, string salesChannel) =>
        request is { Status: "Pending", IsDisruption: false } &&
        !(salesChannel == "POS" && request.RefundFee == 0 && PosCounterMistake.IsReason(request.Reason));

    private async Task<CustomerLookupTicketDto?> LoadOrderTicketAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.OrderId == orderId && o.ShowtimeId != null)
            .Select(o => new
            {
                o.OrderId,
                o.OrderCode,
                o.Status,
                o.PaymentNeedsReview,
                ShowtimeCancelled = o.Showtime.SalesStatus == "Cancelled",
                HasDeliveredProducts = o.OrderProducts.Any(line => line.FulfilledAtUtc != null),
                TotalAmount = o.TotalAmount ?? (o.Subtotal - o.RewardDiscount),
                MovieTitle = o.Showtime.Movie.Title,
                AgeRating = o.Showtime.Movie.AgeRating,
                o.Showtime.FormatCode,
                Room = o.Showtime.Auditorium.AuditoriumName,
                o.Showtime.StartsAtUtc,
                o.Showtime.EndsAtUtc,
                Tickets = db.Tickets
                    .Where(t => t.OrderId == o.OrderId)
                    .OrderBy(t => t.SeatCodeAtSale)
                    .Select(t => new
                    {
                        t.TicketCode,
                        t.QrToken,
                        t.SeatCodeAtSale,
                        t.CheckedInAtUtc,
                        t.CancelledAtUtc
                    }).ToList(),
                Combos = o.OrderProducts.Select(op => new
                {
                    op.ProductNameAtSale,
                    op.Quantity,
                    LineTotal = op.LineAmount ?? (op.UnitPrice * op.Quantity)
                }).ToList(),
                o.PaymentMethod,
                o.SalesChannel,
                Refunds = o.RefundRequests.ToList()
            })
            .SingleOrDefaultAsync(ct);

        if (order is null || order.Tickets.Count == 0) return null;

        DateTime nowUtc = DateTime.UtcNow;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        var attendance = TicketAttendance.Of(order.Tickets, t => t.CancelledAtUtc != null, t => t.CheckedInAtUtc != null,
            order.StartsAtUtc, order.EndsAtUtc, settings.GateClosesAfterStartMinutes, nowUtc);
        var latestRefund = RefundPolicy.Latest(order.Refunds);
        bool isCheckedIn = order.Tickets.Any(t => t.CheckedInAtUtc != null);
        bool isRefunded = order.Status == "Refunded" || latestRefund?.Status == "Refunded" || order.Tickets.All(t => t.CancelledAtUtc != null);
        bool isRefundApproved = !isRefunded && latestRefund?.Status == "Approved";
        bool isRefundPending = !isRefunded && (latestRefund?.Status == "Pending" || isRefundApproved);

        bool isDisrupted = isRefundPending && latestRefund!.IsDisruption;

        string status = order.PaymentNeedsReview ? "Chờ xác minh thanh toán" :
            isRefunded ? "Đã hoàn vé"
            : isRefundPending
                ? RefundPolicy.CustomerStatus(order.ShowtimeCancelled, isDisrupted, isRefundApproved)
                : order.ShowtimeCancelled ? "Suất chiếu đã hủy"
                : attendance.Status is { } attended ? attended
                    : latestRefund?.Status == "Expired" ? "Đã hết hạn hoàn vé"
                    : latestRefund?.Status == "Rejected" ? RefundPolicy.RejectedStatus
                    : "Hợp lệ · Chưa soát vé";

        int activeTicketCount = Math.Max(1, order.Tickets.Count(t => t.CancelledAtUtc == null));
        // Yêu cầu đã bị từ chối thì lần gửi sau tính phí theo quy định hiện tại.
        var feeSource = isRefundPending || isRefunded ? latestRefund : null;
        decimal fee = feeSource?.RefundFee ?? RefundPolicy.Fee(order.TotalAmount, activeTicketCount, settings.FixedRefundFee);
        decimal net = Math.Max(0, order.TotalAmount - fee - (feeSource?.PriorPaidAmount ?? 0));
        var local = ToLocal(order.StartsAtUtc);
        var addOnIds = db.WebVnpayPayments.Where(p => p.OrderId == orderId && p.State == "Paid" && p.AddOnOrderId != null)
            .Select(p => p.AddOnOrderId);
        var addOnOrders = await db.Orders.AsNoTracking().Where(o => addOnIds.Contains(o.OrderId))
            .OrderBy(o => o.CreatedAtUtc).ThenBy(o => o.OrderId)
            .Select(o => new
            {
                o.OrderId, o.OrderCode, o.Status, Total = o.TotalAmount ?? o.Subtotal,
                Products = o.OrderProducts.Select(line => new CustomerTicketComboDto(
                    line.ProductNameAtSale, line.Quantity, line.LineAmount ?? line.UnitPrice * line.Quantity)).ToList(),
                Delivered = o.OrderProducts.Any(line => line.FulfilledAtUtc != null),
                o.PaymentMethod, o.PaymentNeedsReview, o.SalesChannel, Refunds = o.RefundRequests.ToList()
            }).ToListAsync(ct);
        var addOns = addOnOrders.Select(o =>
        {
            var refund = RefundPolicy.Latest(o.Refunds);
            bool hasRefund = refund?.Status is "Pending" or "Approved";
            string addOnStatus = o.Status == "Refunded" ? "Đã hoàn tiền" : refund?.Status switch
            {
                "Pending" => "Chờ duyệt hoàn",
                "Approved" => "Đã duyệt · Chờ hoàn tiền",
                _ when o.Delivered => "Đã giao",
                "Rejected" => "Yêu cầu hoàn bị từ chối",
                _ => "Đã thanh toán"
            };
            return new CustomerAddOnDto(o.OrderId, o.OrderCode, o.Total, o.Products, addOnStatus,
                o.Status == "Paid" && !o.PaymentNeedsReview && !hasRefund && !o.Delivered && !order.ShowtimeCancelled &&
                    order.StartsAtUtc > nowUtc.AddMinutes(settings.RefundCutoffMinutes),
                RefundPolicy.CustomerNote(o.OrderCode, o.PaymentMethod, o.Refunds),
                // Bắp nước gửi kèm vé thì rút cùng vé bằng một nút.
                CanWithdraw(refund, o.SalesChannel) && !(isRefundPending && !isRefundApproved && !isDisrupted));
        }).ToArray();

        var remaining = order.Tickets.Where(t => t.CancelledAtUtc == null && t.CheckedInAtUtc == null)
            .Select(t => t.QrToken).ToArray();

        return new CustomerLookupTicketDto(
            order.OrderId,
            order.OrderCode,
            order.Tickets[0].TicketCode,
            order.PaymentNeedsReview || order.ShowtimeCancelled || isRefundPending ? Guid.Empty : order.Tickets[0].QrToken,
            order.MovieTitle,
            order.FormatCode,
            string.IsNullOrWhiteSpace(order.AgeRating) ? "P" : order.AgeRating,
            order.Room,
            local.ToString("HH:mm"),
            local.ToString("dd/MM/yyyy"),
            order.Tickets.Select(t => t.SeatCodeAtSale).ToArray(),
            order.Combos.Select(c => new CustomerTicketComboDto(c.ProductNameAtSale, c.Quantity, c.LineTotal)).ToArray(),
            order.TotalAmount,
            status,
            latestRefund?.RequestCode,
            fee,
            net,
            CanAddCombo: order.Status == "Paid" && !order.PaymentNeedsReview && !order.ShowtimeCancelled && order.StartsAtUtc > nowUtc &&
                !isCheckedIn && !isRefundPending && !isRefunded,
            CanRequestRefund: order.Status == "Paid" && !order.PaymentNeedsReview && !order.ShowtimeCancelled && !order.HasDeliveredProducts && !isCheckedIn && !isRefundPending && !isRefunded && order.StartsAtUtc > nowUtc.AddMinutes(settings.RefundCutoffMinutes),
            RefundCutoffMinutes: settings.RefundCutoffMinutes,
            // Cổng không nhận vé đang chờ hoàn, nên không đưa mã cho đến khi khách rút yêu cầu.
            QrPayload: attendance.CanStillEnter && !isRefunded && !isRefundPending && !order.PaymentNeedsReview &&
                !order.ShowtimeCancelled ? OrderTicketQr.Create(remaining) : null,
            AddOns: addOns,
            DisruptionReason: isDisrupted && latestRefund!.DisruptedByUserId is null ? latestRefund.Reason : null,
            RefundNote: RefundPolicy.CustomerNote(order.OrderCode, order.PaymentMethod, order.Refunds),
            CanWithdrawRefund: !isRefunded && CanWithdraw(latestRefund, order.SalesChannel));
    }

    private static DateTimeOffset ToLocal(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);
}
