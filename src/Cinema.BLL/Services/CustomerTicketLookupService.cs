using System.Data;
using System.Text.RegularExpressions;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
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
    int RefundCutoffMinutes = 60);

public sealed record CustomerAddComboRequest(
    int OrderId,
    IReadOnlyList<CustomerComboChoiceDto> Combos);

public sealed record CustomerRefundRequestDto(
    int OrderId,
    string? Reason);

public sealed record CustomerLookupResult<T>(
    bool Ok,
    string? Error = null,
    T? Data = default,
    bool Forbidden = false);

public sealed class CustomerTicketLookupService(
    CinemaDbContext db,
    PosConcessionService posConcessions,
    CustomerSettingsService settingsService)
{
    public async Task<CustomerLookupTicketDto?> LookupAsync(string query, CancellationToken ct = default)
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
        if (orderId is null && cleanedPhone.Length >= 9)
        {
            orderId = await db.Orders.AsNoTracking()
                .Where(o => o.Member != null && o.Member.Phone == cleanedPhone && o.ShowtimeId != null && (o.Status == "Paid" || o.Status == "Refunded"))
                .OrderByDescending(o => o.CreatedAtUtc)
                .Select(o => (int?)o.OrderId)
                .FirstOrDefaultAsync(ct);
        }

        if (orderId is null) return null;
        return await LoadOrderTicketAsync(orderId.Value, ct);
    }

    public async Task<IReadOnlyList<CustomerComboProductDto>> GetAvailableCombosAsync(CancellationToken ct = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        var items = await posConcessions.Catalog(nowUtc).ToListAsync(ct);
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
        int actorUserId,
        CancellationToken ct = default)
    {
        var choices = (req.Combos ?? [])
            .Where(c => c is not null && c.ProductId > 0 && c.Quantity > 0)
            .GroupBy(c => c.ProductId)
            .Select(g => new CustomerComboChoiceDto(g.Key, Math.Min(10, g.Sum(x => x.Quantity))))
            .ToArray();

        if (req.OrderId <= 0 || choices.Length == 0)
            return new(false, "Vui lòng chọn ít nhất 1 combo bắp nước.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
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
            if (order.Status != "Paid")
                return new(false, "Chỉ có thể mua thêm bắp nước cho đơn vé đã thanh toán.");

            bool anyCheckedIn = await db.Tickets.AsNoTracking()
                .AnyAsync(t => t.OrderId == order.OrderId && t.CheckedInAtUtc != null, ct);
            if (anyCheckedIn)
                return new(false, "Vé đã vào rạp, không thể gắn thêm combo trực tuyến.");

            bool hasRefund = await db.RefundRequests.AsNoTracking()
                .AnyAsync(r => r.OrderId == order.OrderId && (r.Status == "Pending" || r.Status == "Approved" || r.Status == "Refunded"), ct);
            if (hasRefund)
                return new(false, "Đơn vé đang chờ hoàn tiền, không thể mua thêm bắp nước.");

            DateTime nowUtc = DateTime.UtcNow;
            int[] prodIds = choices.Select(c => c.ProductId).ToArray();
            var catalog = await posConcessions.Catalog(nowUtc, prodIds).ToDictionaryAsync(p => p.ProductId, ct);

            decimal addedTotal = 0;
            var createdLines = new List<(OrderProduct Line, int AddedQty)>();

            foreach (var ch in choices)
            {
                if (!catalog.TryGetValue(ch.ProductId, out var prod) || ch.Quantity > prod.AvailableQuantity)
                    return new(false, "Một số bắp nước đã hết hàng hoặc không đủ số lượng.");

                var existing = order.OrderProducts.FirstOrDefault(op => op.ProductId == ch.ProductId);
                if (existing is not null)
                {
                    existing.Quantity += ch.Quantity;
                    createdLines.Add((existing, ch.Quantity));
                }
                else
                {
                    var line = new OrderProduct
                    {
                        OrderId = order.OrderId,
                        ProductId = prod.ProductId,
                        ProductNameAtSale = prod.Name,
                        Quantity = ch.Quantity,
                        UnitPrice = prod.Price
                    };
                    db.OrderProducts.Add(line);
                    createdLines.Add((line, ch.Quantity));
                }
                addedTotal += prod.Price * ch.Quantity;
            }

            order.Subtotal += addedTotal;
            // Ensure CK_Orders_Payment stays satisfied if original order was 0 VND (100% points)
            if (order.Subtotal > order.RewardDiscount && string.IsNullOrWhiteSpace(order.PaymentMethod))
            {
                order.PaymentMethod = "VietQR";
                order.BankReference = $"WEB-ADDON-{Guid.NewGuid():N}"[..32].ToUpperInvariant();
                order.CashReceived = null;
            }
            await db.SaveChangesAsync(ct);

            db.StockMovements.AddRange(createdLines.Select(x => new StockMovement
            {
                ProductId = x.Line.ProductId,
                OrderProductId = x.Line.OrderProductId,
                MovementType = "Sale",
                QuantityDelta = -x.AddedQty,
                CreatedByUserId = actorUserId,
                CreatedAtUtc = nowUtc
            }));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var updated = await LoadOrderTicketAsync(order.OrderId, ct);
            return new(true, null, updated);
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
            ? "Khách hàng yêu cầu hoàn vé trực tuyến"
            : req.Reason.Trim();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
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
            if (order.Status != "Paid")
                return new(false, "Đơn vé không ở trạng thái đã thanh toán để hoàn tiền.");

            var settings = await settingsService.GetEffectiveSettingsAsync(ct);
            DateTime nowUtc = DateTime.UtcNow;
            if (order.Showtime.StartsAtUtc < nowUtc.AddMinutes(settings.RefundCutoffMinutes))
                return new(false, $"Chỉ hỗ trợ yêu cầu hoàn vé trước giờ chiếu tối thiểu {settings.RefundCutoffMinutes} phút.");

            var ticketList = await db.Tickets.AsNoTracking()
                .Where(t => t.OrderId == order.OrderId)
                .Select(t => new { t.CheckedInAtUtc, t.CancelledAtUtc })
                .ToListAsync(ct);
            if (ticketList.Any(t => t.CheckedInAtUtc != null))
                return new(false, "Vé đã được soát vào rạp, không thể hoàn tiền.");

            bool existingPending = await db.RefundRequests.AsNoTracking()
                .AnyAsync(r => r.OrderId == order.OrderId && (r.Status == "Pending" || r.Status == "Approved" || r.Status == "Refunded"), ct);
            if (existingPending)
                return new(false, "Đơn vé này đã có yêu cầu hoàn tiền trước đó.");

            decimal paidAmount = Math.Max(0, order.TotalAmount ?? (order.Subtotal - order.RewardDiscount));
            int activeTickets = Math.Max(1, ticketList.Count(t => t.CancelledAtUtc == null));
            decimal fee = Math.Min(settings.FixedRefundFee * activeTickets, paidAmount);

            db.RefundRequests.Add(new RefundRequest
            {
                RequestCode = $"RF-{Guid.NewGuid():N}"[..18].ToUpperInvariant(),
                OrderId = order.OrderId,
                RequestedByUserId = actorUserId,
                RequestedAtUtc = nowUtc,
                Reason = reason,
                RequestNote = "Gửi từ trang Tra Cứu Vé Web Khách Hàng",
                Status = "Pending",
                PaidOrderAmount = paidAmount,
                RefundFee = fee
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var updated = await LoadOrderTicketAsync(order.OrderId, ct);
            return new(true, null, updated);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<CustomerLookupTicketDto?> LoadOrderTicketAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.OrderId == orderId && o.ShowtimeId != null)
            .Select(o => new
            {
                o.OrderId,
                o.OrderCode,
                o.Status,
                TotalAmount = o.TotalAmount ?? (o.Subtotal - o.RewardDiscount),
                MovieTitle = o.Showtime.Movie.Title,
                AgeRating = o.Showtime.Movie.AgeRating,
                o.Showtime.FormatCode,
                Room = o.Showtime.Auditorium.AuditoriumName,
                o.Showtime.StartsAtUtc,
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
                LatestRefund = o.RefundRequests
                    .OrderByDescending(r => r.RequestedAtUtc)
                    .Select(r => new { r.RequestCode, r.Status, r.RefundFee, r.PaidOrderAmount })
                    .FirstOrDefault()
            })
            .SingleOrDefaultAsync(ct);

        if (order is null || order.Tickets.Count == 0) return null;

        DateTime nowUtc = DateTime.UtcNow;
        bool isCheckedIn = order.Tickets.Any(t => t.CheckedInAtUtc != null);
        bool isRefunded = order.Status == "Refunded" || order.LatestRefund?.Status == "Refunded" || order.Tickets.All(t => t.CancelledAtUtc != null);
        bool isRefundPending = !isRefunded && (order.LatestRefund?.Status == "Pending" || order.LatestRefund?.Status == "Approved");

        string status = isRefunded
            ? "Đã hoàn vé"
            : isRefundPending
                ? "Chờ duyệt hoàn vé"
                : isCheckedIn
                    ? "Đã vào rạp"
                    : "Hợp lệ · Chưa soát vé";

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        int activeTicketCount = Math.Max(1, order.Tickets.Count(t => t.CancelledAtUtc == null));
        decimal fee = order.LatestRefund?.RefundFee ?? Math.Min(settings.FixedRefundFee * activeTicketCount, order.TotalAmount);
        decimal net = Math.Max(0, order.TotalAmount - fee);
        var local = ToLocal(order.StartsAtUtc);

        return new CustomerLookupTicketDto(
            order.OrderId,
            order.OrderCode,
            order.Tickets[0].TicketCode,
            order.Tickets[0].QrToken,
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
            order.LatestRefund?.RequestCode,
            fee,
            net,
            CanAddCombo: order.Status == "Paid" && !isCheckedIn && !isRefundPending && !isRefunded,
            CanRequestRefund: order.Status == "Paid" && !isCheckedIn && !isRefundPending && !isRefunded && order.StartsAtUtc >= nowUtc.AddMinutes(settings.RefundCutoffMinutes),
            RefundCutoffMinutes: settings.RefundCutoffMinutes);
    }

    private static DateTimeOffset ToLocal(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);
}
