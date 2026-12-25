using System.Data;
using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed record CustomerSeatDto(
    int SeatId,
    string Code,
    int Row,
    int Column,
    string SeatType,
    string Status,
    decimal Price);

public sealed record CustomerComboProductDto(
    int ProductId,
    string Code,
    string Name,
    string Category,
    string Desc,
    string Img,
    decimal Price,
    decimal ListPrice,
    long AvailableQty);

public sealed record CustomerBookingInitDto(
    int ShowtimeId,
    int MovieId,
    string MovieTitle,
    string MoviePoster,
    string MovieAge,
    int MovieDuration,
    string Format,
    string Room,
    string Time,
    string DateDisplay,
    string DateIso,
    int RowCount,
    int ColumnCount,
    IReadOnlyList<CustomerSeatDto> Seats,
    IReadOnlyList<CustomerComboProductDto> Combos,
    int SeatHoldMinutes = 10,
    int SalesCutoffMinutes = 0,
    CustomerOwnHoldDto? OwnHold = null);

/// <summary>Ghế chính khách đang giữ ở suất này mà chưa sang bước trả tiền.</summary>
public sealed record CustomerOwnHoldDto(int OrderId, string OrderCode, DateTime HoldUntilUtc, int HoldSeconds, string[] SeatCodes);

public sealed record CustomerHoldRequest(
    int ShowtimeId,
    int[] SeatIds,
    int? PreviousOrderId = null);

public sealed record CustomerHoldResponseDto(
    int OrderId,
    string OrderCode,
    DateTime HoldUntilUtc,
    int HoldSeconds,
    string[] SeatCodes,
    decimal TicketSubtotal);

public sealed record CustomerComboChoiceDto(
    int ProductId,
    int Quantity);

public sealed record CustomerConfirmBookingRequest(
    int OrderId,
    string PaymentMethod,
    bool UsePoints,
    IReadOnlyList<CustomerComboChoiceDto>? Combos,
    string? VoucherCode = null,
    bool UseFreeTicket = false);

public sealed record CustomerIssuedTicketItemDto(
    int TicketId,
    string TicketCode,
    Guid QrToken,
    string SeatCode,
    string SeatType,
    decimal FacePrice);

public sealed record CustomerBookingReceiptDto(
    int OrderId,
    string OrderCode,
    string PrimaryTicketCode,
    string Movie,
    string Format,
    string Room,
    string Time,
    string Date,
    string[] Seats,
    IReadOnlyList<CustomerTicketComboDto> Combos,
    decimal Subtotal,
    decimal Discount,
    decimal Total,
    long EarnedPoints,
    string PaymentMethod,
    string Status,
    IReadOnlyList<CustomerIssuedTicketItemDto> Tickets,
    string QrPayload);

public sealed record CustomerBookingResult<T>(
    bool Ok,
    string? Error = null,
    T? Data = default,
    PosVnpayCheckout? Payment = null,
    decimal? QuotedTotal = null,
    decimal? QuotedDiscount = null);

public sealed class CustomerBookingService(
    CinemaDbContext db,
    PosShowtimeService posShowtimes,
    PosConcessionService posConcessions,
    CustomerSettingsService settingsService,
    ITicketMailQueue ticketMail)
{
    private const int DefaultHoldMinutes = 10;
    public async Task<CustomerBookingInitDto?> GetBookingInitAsync(int showtimeId, int? userAccountId = null, CancellationToken ct = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        var showtime = await db.Showtimes.AsNoTracking().ForSaleAt(db, nowUtc)
            .Where(s => s.ShowtimeId == showtimeId)
            .Select(s => new
            {
                s.ShowtimeId,
                s.MovieId,
                s.Movie.Title,
                s.Movie.PosterUrl,
                s.Movie.AgeRating,
                s.Movie.DurationMinutes,
                s.FormatCode,
                s.StartsAtUtc,
                s.Auditorium.AuditoriumName,
                s.Auditorium.RowCount,
                s.Auditorium.ColumnCount
            })
            .SingleOrDefaultAsync(ct);

        if (showtime is null) return null;

        var seatMap = await posShowtimes.GetSeatMapAsync(showtimeId, ct);
        if (seatMap is null) return null;

        var ownSeats = userAccountId is not int user ? [] : await (from seat in db.ShowtimeSeats.AsNoTracking()
            join order in db.Orders.AsNoTracking() on seat.HeldByOrderId equals (int?)order.OrderId
            where seat.ShowtimeId == showtimeId && seat.HoldUntilUtc > nowUtc && !seat.IsBlocked && seat.Seat.IsActive &&
                order.CreatedByUserId == user && order.SalesChannel == "Web" && order.Status == "Draft"
            orderby order.OrderId descending, seat.Seat.RowNumber, seat.Seat.ColumnNumber
            select new { order.OrderId, order.OrderCode, seat.SeatId, seat.Seat.SeatCode, HoldUntilUtc = seat.HoldUntilUtc!.Value })
            .ToListAsync(ct);
        var ownSeatIds = ownSeats.Select(s => s.SeatId).ToHashSet();
        CustomerOwnHoldDto? ownHold = null;
        if (ownSeats.Count > 0)
        {
            var latest = ownSeats.Where(s => s.OrderId == ownSeats[0].OrderId).ToArray();
            DateTime until = DateTime.SpecifyKind(latest.Min(s => s.HoldUntilUtc), DateTimeKind.Utc);
            ownHold = new(latest[0].OrderId, latest[0].OrderCode, until,
                Math.Max(1, (int)(until - nowUtc).TotalSeconds), latest.Select(s => s.SeatCode).ToArray());
        }

        var seats = seatMap.Seats
            .OrderBy(s => s.Row)
            .ThenBy(s => s.Column)
            .Select(s => new CustomerSeatDto(
                s.SeatId,
                s.Code,
                s.Row,
                s.Column,
                s.SeatType,
                (ownSeatIds.Contains(s.SeatId) ? PosSeatAvailability.Available : s.Availability).ToString(),
                s.Price ?? DefaultPrice(s.SeatType)))
            .ToArray();

        var concessionItems = await posConcessions.Catalog(nowUtc, SaleChannel.Web).ToListAsync(ct);
        var productMeta = await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .ToDictionaryAsync(p => p.ProductId, ct);

        var combos = concessionItems
            .Where(c => c.AvailableQuantity > 0)
            .Select(c =>
            {
                productMeta.TryGetValue(c.ProductId, out var meta);
                string category = meta?.CategoryCode ?? "Combo";
                return new CustomerComboProductDto(
                    c.ProductId,
                    meta?.ProductCode ?? $"FNB-{c.ProductId}",
                    c.Name,
                    category,
                    meta?.Description ?? "Bắp nước chuẩn rạp Storyline Cinema",
                    string.IsNullOrWhiteSpace(c.ImageUrl) ? "/images/concessions/demo/combo.jpg" : c.ImageUrl,
                    c.Price,
                    meta?.ListPrice ?? c.Price,
                    c.AvailableQuantity);
            })
            .OrderByDescending(c => c.Category == "Combo")
            .ThenBy(c => c.ProductId)
            .ToArray();

        var local = ToLocal(showtime.StartsAtUtc);
        return new CustomerBookingInitDto(
            showtime.ShowtimeId,
            showtime.MovieId,
            showtime.Title,
            string.IsNullOrWhiteSpace(showtime.PosterUrl) ? "/images/posters/demo/action.jpg" : showtime.PosterUrl,
            string.IsNullOrWhiteSpace(showtime.AgeRating) ? "P" : showtime.AgeRating,
            showtime.DurationMinutes,
            showtime.FormatCode,
            showtime.AuditoriumName,
            local.ToString("HH:mm"),
            local.ToString("dd/MM/yyyy"),
            DateOnly.FromDateTime(local.DateTime).ToString("yyyy-MM-dd"),
            showtime.RowCount,
            showtime.ColumnCount,
            seats,
            combos,
            settings.SeatHoldMinutes,
            settings.SalesCutoffMinutes,
            ownHold);
    }

    public async Task<CustomerBookingResult<CustomerHoldResponseDto>> HoldSeatsAsync(
        int userAccountId,
        CustomerHoldRequest req,
        CancellationToken ct = default)
    {
        if (req.SeatIds is not { Length: > 0 })
            return new(false, "Vui lòng chọn ít nhất 1 ghế.");
        if (req.SeatIds.Length > 8)
            return new(false, "Mỗi đơn đặt tối đa 8 ghế.");

        int[] seatIds = req.SeatIds.Distinct().OrderBy(id => id).ToArray();
        if (seatIds.Length != req.SeatIds.Length || seatIds.Any(id => id <= 0))
            return new(false, "Danh sách ghế không hợp lệ.");

        var member = await db.Members.AsNoTracking()
            .FirstOrDefaultAsync(m => m.UserAccountId == userAccountId, ct);
        if (member is null)
            return new(false, "Vui lòng đăng nhập tài khoản hội viên để giữ ghế và đặt vé.");
        if (!member.IsActive)
            return new(false, CustomerAuthService.InactiveMemberMessage);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{req.ShowtimeId}", ct);

            var settings = await settingsService.GetEffectiveSettingsAsync(ct);
            int holdMinutes = settings.SeatHoldMinutes > 0 ? settings.SeatHoldMinutes : DefaultHoldMinutes;

            DateTime nowUtc = DateTime.UtcNow;
            var showtime = await db.Showtimes.AsNoTracking().ForSaleAt(db, nowUtc)
                .Where(s => s.ShowtimeId == req.ShowtimeId)
                .Select(s => new { s.ShowtimeId, s.StartsAtUtc, s.FormatCode })
                .SingleOrDefaultAsync(ct);

            if (showtime is null)
                return new(false, "Suất chiếu đã đóng bán hoặc không tồn tại.");

            // Release any prior active Draft hold by this same member on this showtime
            await ReleaseDraftHoldsForMemberAsync(member.MemberId, req.ShowtimeId, req.PreviousOrderId, ct);

            var seats = await db.ShowtimeSeats
                .Include(s => s.Seat)
                .Where(s => s.ShowtimeId == req.ShowtimeId && seatIds.Contains(s.SeatId))
                .OrderBy(s => s.Seat.RowNumber)
                .ThenBy(s => s.Seat.ColumnNumber)
                .ToListAsync(ct);

            if (seats.Count != seatIds.Length)
                return new(false, "Một số ghế được chọn không thuộc phòng chiếu này.");

            var soldIds = await db.Tickets.AsNoTracking()
                .Where(t => t.ShowtimeId == req.ShowtimeId && t.CancelledAtUtc == null && seatIds.Contains(t.SeatId))
                .Select(t => t.SeatId)
                .ToListAsync(ct);

            var unavailable = seats.Where(s =>
                s.IsBlocked || !s.Seat.IsActive || soldIds.Contains(s.SeatId) || (s.HoldUntilUtc != null && s.HoldUntilUtc > nowUtc))
                .Select(s => s.Seat.SeatCode)
                .ToArray();

            if (unavailable.Length > 0)
                return new(false, $"Ghế {string.Join(", ", unavailable)} vừa có khách khác chọn hoặc không còn trống. Vui lòng chọn ghế khác.");

            // Server-side anti-orphan-seat check (matches POS rules!)
            var seatMap = await posShowtimes.GetSeatMapAsync(req.ShowtimeId, ct);
            if (seatMap is not null)
            {
                var gaps = PosSeatSelectionRules.FindGaps(seatMap.Seats, seatIds.ToHashSet());
                if (gaps.Count > 0)
                    return new(false, $"Không được để trống 1 ghế lẻ giữa hàng ({string.Join(", ", gaps.Select(g => g.Code))}). Vui lòng chọn liền kề.");
            }

            var prices = await PosTicketPricing.GetAsync(db, req.ShowtimeId, showtime.FormatCode, showtime.StartsAtUtc, ct);
            decimal ticketSubtotal = seats.Sum(s => prices.TryGetValue(s.SeatType, out var p) ? p : DefaultPrice(s.SeatType));

            DateTime holdEnd = nowUtc.AddMinutes(holdMinutes);
            DateTime expiresUtc = new DateTime(
                Math.Min(holdEnd.Ticks, showtime.StartsAtUtc.AddMinutes(-settings.SalesCutoffMinutes).Ticks) / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond,
                DateTimeKind.Utc);
            if (expiresUtc <= nowUtc)
                return new(false, "Suất chiếu sắp bắt đầu, không thể giữ ghế trực tuyến.");

            var order = new Order
            {
                OrderCode = $"WEB-{Guid.NewGuid():N}"[..24].ToUpperInvariant(),
                ShowtimeId = req.ShowtimeId,
                MemberId = member.MemberId,
                CreatedByUserId = userAccountId,
                ShiftId = null,
                SalesChannel = "Web",
                Status = "Draft",
                Subtotal = ticketSubtotal,
                RewardDiscount = 0,
                CreatedAtUtc = nowUtc
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);

            foreach (var seat in seats)
            {
                seat.HeldByOrderId = order.OrderId;
                seat.HoldUntilUtc = expiresUtc;
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            int holdSeconds = Math.Max(1, (int)(expiresUtc - nowUtc).TotalSeconds);
            return new(true, null, new CustomerHoldResponseDto(
                order.OrderId,
                order.OrderCode,
                expiresUtc,
                holdSeconds,
                seats.Select(s => s.Seat.SeatCode).ToArray(),
                ticketSubtotal));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> ReleaseHoldAsync(int userAccountId, int orderId, CancellationToken ct = default)
    {
        int? showtimeId = await db.Orders.AsNoTracking().Where(o => o.OrderId == orderId && o.CreatedByUserId == userAccountId)
            .Select(o => o.ShowtimeId).SingleOrDefaultAsync(ct);
        if (showtimeId is not int show)
            return false;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Web.Checkout:{orderId}", ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{show}", ct);
        var order = await db.Orders
            .FirstOrDefaultAsync(o => o.OrderId == orderId && o.CreatedByUserId == userAccountId && o.SalesChannel == "Web" && o.Status == "Draft", ct);
        if (order is null) return false;

        var heldSeats = await db.ShowtimeSeats
            .Where(s => s.HeldByOrderId == orderId)
            .ToListAsync(ct);
        foreach (var s in heldSeats)
        {
            s.HeldByOrderId = null;
            s.HoldUntilUtc = null;
        }
        order.Status = "Cancelled";
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<CustomerBookingResult<CustomerBookingReceiptDto>> ConfirmBookingAsync(
        int userAccountId,
        CustomerConfirmBookingRequest req, bool gatewayEnabled, bool quoteOnly,
        CancellationToken ct = default) =>
        await ProcessBookingAsync(userAccountId, req, gatewayEnabled, quoteOnly, null, ct);

    internal Task<CustomerBookingResult<CustomerBookingReceiptDto>> CompletePaymentAsync(
        int userAccountId, CustomerConfirmBookingRequest req, PosVnpayNotification notification, CancellationToken ct) =>
        ProcessBookingAsync(userAccountId, req, true, false, notification, ct);

    private async Task<CustomerBookingResult<CustomerBookingReceiptDto>> ProcessBookingAsync(
        int userAccountId, CustomerConfirmBookingRequest req, bool gatewayEnabled, bool quoteOnly,
        PosVnpayNotification? notification, CancellationToken ct)
    {
        if (req.OrderId <= 0)
            return new(false, "Chưa có lượt giữ ghế hợp lệ. Vui lòng chọn lại ghế.");

        var comboChoices = (req.Combos ?? [])
            .Where(c => c is not null && c.ProductId > 0 && c.Quantity > 0)
            .GroupBy(c => c.ProductId)
            .Select(g => new CustomerComboChoiceDto(g.Key, (int)Math.Min(10, g.Sum(x => (long)x.Quantity))))
            .ToArray();

        int? showtimeId = await db.Orders.AsNoTracking().Where(o => o.OrderId == req.OrderId && o.CreatedByUserId == userAccountId)
            .Select(o => o.ShowtimeId).SingleOrDefaultAsync(ct);
        if (showtimeId is not int show)
            return new(false, "Không tìm thấy đơn giữ ghế.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Web.Checkout:{req.OrderId}", ct);
            if (comboChoices.Length > 0)
                await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{show}", ct);
            var order = await db.Orders
                .Include(o => o.Showtime).ThenInclude(s => s.Movie)
                .Include(o => o.Showtime).ThenInclude(s => s.Auditorium)
                .Include(o => o.Member)
                .FirstOrDefaultAsync(o => o.OrderId == req.OrderId && o.CreatedByUserId == userAccountId && o.SalesChannel == "Web", ct);

            if (order is null || order.ShowtimeId is null || order.Member is null)
                return new(false, "Không tìm thấy đơn giữ ghế.");

            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{order.MemberId!.Value}", ct);
            await db.Entry(order.Member).ReloadAsync(ct);
            if (!order.Member.IsActive)
                return new(false, CustomerAuthService.InactiveMemberMessage);

            DateTime nowUtc = DateTime.UtcNow;
            var attempt = await db.WebVnpayPayments.SingleOrDefaultAsync(p => p.OrderId == order.OrderId &&
                p.Purpose == "Booking" && (p.State == "Waiting" || p.State == "Paid"), ct);
            if (notification is not null && attempt?.AttemptId == notification.AttemptId && attempt.State == "Paid")
                return new(true, null);
            if (notification is null && order.Status == "PendingPayment" && attempt is { State: "Waiting" } &&
                attempt.ExpiresAtUtc > nowUtc && !quoteOnly)
                return attempt.RequestJson == JsonSerializer.Serialize(req)
                    ? new(true, null, Payment: WebPaymentService.Checkout(attempt, order.OrderCode))
                    : new(false, "Đơn đã có báo giá chờ thanh toán. Hãy kiểm tra giao dịch hiện tại.");
            if (order.Status != (notification is null ? "Draft" : "PendingPayment"))
                return new(false, "Đơn giữ ghế đã được xử lý hoặc hết hạn.");
            BookingQuote? frozen = null;
            if (notification is not null)
            {
                if (attempt?.AttemptId != notification.AttemptId || attempt.State != "Waiting" || attempt.ExpiresAtUtc <= nowUtc ||
                    notification.AmountInMinorUnits != attempt.Amount * 100 || string.IsNullOrWhiteSpace(notification.TransactionNo))
                    return new(false, "Giao dịch không khớp với đơn chờ thanh toán.");
                frozen = JsonSerializer.Deserialize<BookingQuote>(attempt.QuoteJson);
                if (frozen is null)
                    return new(false, "Không đọc được báo giá đã giữ cho giao dịch này.");
            }
            // Dừng bán chỉ chặn đơn mới. Khách đã sang VNPAY thì vẫn nhận vé, trừ khi suất bị hủy.
            var usableShowtimes = notification is null
                ? db.Showtimes.ForSaleAt(db, nowUtc)
                : db.Showtimes.Where(s => s.SalesStatus != "Cancelled" && s.StartsAtUtc > nowUtc);
            if (!await usableShowtimes.AnyAsync(s => s.ShowtimeId == show, ct))
                return new(false, "Suất chiếu đã đóng bán hoặc không còn hiệu lực.");
            var seats = await db.ShowtimeSeats
                .Include(s => s.Seat)
                .Where(s => s.ShowtimeId == order.ShowtimeId.Value && s.HeldByOrderId == order.OrderId)
                .OrderBy(s => s.Seat.RowNumber)
                .ThenBy(s => s.Seat.ColumnNumber)
                .ToListAsync(ct);

            if (seats.Count == 0 || seats.Any(s => s.HoldUntilUtc == null || s.HoldUntilUtc <= nowUtc))
                return new(false, "Đã hết thời gian giữ ghế. Vui lòng chọn lại ghế.");

            int[] seatIds = seats.Select(s => s.SeatId).ToArray();
            bool anySold = await db.Tickets.AsNoTracking().AnyAsync(t =>
                t.ShowtimeId == order.ShowtimeId.Value && t.CancelledAtUtc == null && seatIds.Contains(t.SeatId), ct);
            if (anySold || seats.Any(s => s.IsBlocked || !s.Seat.IsActive))
                return new(false, "Một số ghế không còn khả dụng. Vui lòng chọn lại.");

            Dictionary<int, decimal> ticketPrices;
            if (frozen is null)
            {
                var prices = await PosTicketPricing.GetAsync(db, show, order.Showtime.FormatCode, order.Showtime.StartsAtUtc, ct);
                ticketPrices = seats.ToDictionary(s => s.SeatId,
                    s => prices.TryGetValue(s.SeatType, out var price) ? price : DefaultPrice(s.SeatType));
            }
            else
            {
                ticketPrices = frozen.Seats.ToDictionary(s => s.Key, s => s.Value);
                if (ticketPrices.Count != seatIds.Length || seatIds.Any(id => !ticketPrices.ContainsKey(id)))
                    return new(false, "Ghế không khớp với báo giá đã giữ.");
                comboChoices = frozen.Combos.Select(line => new CustomerComboChoiceDto(line.ProductId, line.Quantity)).ToArray();
            }
            decimal ticketTotal = ticketPrices.Values.Sum();

            // Validate & attach combos
            var addedCombos = new List<OrderProduct>();
            decimal comboTotal = 0;
            if (comboChoices.Length > 0)
            {
                int[] prodIds = comboChoices.Select(c => c.ProductId).ToArray();
                var catalog = await posConcessions.Catalog(nowUtc,
                    notification is null ? SaleChannel.Web : SaleChannel.Any, prodIds, notification?.AttemptId).ToDictionaryAsync(p => p.ProductId, ct);
                var quotedProducts = frozen?.Combos.ToDictionary(p => p.ProductId);
                foreach (var choice in comboChoices)
                {
                    if (!catalog.TryGetValue(choice.ProductId, out var prod) || choice.Quantity > prod.AvailableQuantity)
                        return new(false, "Một số bắp nước đã hết hàng hoặc không đủ số lượng.");

                    var line = new OrderProduct
                    {
                        OrderId = order.OrderId,
                        ProductId = prod.ProductId,
                        ProductNameAtSale = prod.Name,
                        Quantity = choice.Quantity,
                        UnitPrice = quotedProducts?[prod.ProductId].UnitPrice ?? prod.Price
                    };
                    addedCombos.Add(line);
                    comboTotal += line.UnitPrice * line.Quantity;
                }
            }

            decimal subtotal = ticketTotal + comboTotal;

            var rewardId = frozen?.MemberRewardId;
            bool lockReward = frozen is not null;
            var reservedRewards = LoyaltyReservations.ReservedRewards(db, order.Member.MemberId, order.OrderId, nowUtc);
            var reward = req.UseFreeTicket
                ? await db.MemberRewards.Where(r => r.MemberId == order.MemberId && r.Status == "Available" &&
                    (lockReward ? r.MemberRewardId == rewardId : !reservedRewards.Contains(r.MemberRewardId)) &&
                    (r.ExpiresAtUtc == null || r.ExpiresAtUtc > nowUtc))
                    .OrderBy(r => r.ExpiresAtUtc == null).ThenBy(r => r.ExpiresAtUtc).ThenBy(r => r.MemberRewardId)
                    .FirstOrDefaultAsync(ct)
                : null;
            if (req.UseFreeTicket && (reward is null || order.Showtime.FormatCode != "2D"))
                return new(false, "Cần có quyền vé miễn phí còn hiệu lực và chọn suất 2D.");

            int? rewardSeatId = reward is null ? null : ticketPrices.OrderByDescending(p => p.Value).First().Key;
            decimal rewardFace = rewardSeatId is int id ? ticketPrices[id] : 0;
            var voucher = frozen is null
                ? await QuoteVoucherAsync(order, req.VoucherCode, ticketPrices.Values, comboChoices, addedCombos, nowUtc, ct)
                : await LoadHeldVoucherAsync(order, frozen, addedCombos, ct);
            if (voucher.Error is not null)
                return new(false, voucher.Error);
            if (reward is not null && voucher.Code is not null)
                return new(false, "Mỗi đơn chỉ áp dụng quyền vé miễn phí hoặc một mã ưu đãi.");

            decimal ticketDiscount = Math.Min(ticketTotal - rewardFace, voucher.TicketDiscount);
            long pointsToRedeem = frozen?.Points ?? 0;
            if (frozen is null && req.UsePoints)
            {
                long available = await LoyaltyReservations.AvailablePointsAsync(db, order.Member, order.OrderId, ct);
                pointsToRedeem = PosMemberPolicy.MaxRedeemable(available, ticketTotal - rewardFace - ticketDiscount);
                if (pointsToRedeem == 0)
                    return new(false, "Cần ít nhất 100 điểm khả dụng và 10.000đ tiền vé để dùng điểm.");
            }
            decimal pointDiscount = frozen is null ? PosMemberPolicy.GetDiscount(pointsToRedeem) : frozen.PointDiscount ?? pointsToRedeem * 1000m;
            if (frozen is not null)
                ticketDiscount = frozen.Discount - rewardFace - pointDiscount - voucher.ProductDiscount;
            decimal rewardDiscount = rewardFace + ticketDiscount + pointDiscount + voucher.ProductDiscount;
            decimal finalTotal = subtotal - rewardDiscount;
            if (quoteOnly)
                return new(true, null, QuotedTotal: finalTotal, QuotedDiscount: rewardDiscount);

            string? bankRef = null;
            if (finalTotal > 0)
            {
                if (notification is null)
                {
                    if (!gatewayEnabled || !string.Equals(req.PaymentMethod, "VNPAY", StringComparison.OrdinalIgnoreCase))
                        return new(false, "Thanh toán trực tuyến cần cổng VNPAY được cấu hình.");
                    if (finalTotal is < 5_000m or > 9_999_999_999m)
                        return new(false, "Số tiền nằm ngoài mức hỗ trợ của VNPAY.");
                    DateTime expires = seats.Min(s => s.HoldUntilUtc!.Value);
                    if (reward?.ExpiresAtUtc is DateTime rewardExpires && rewardExpires < expires)
                        expires = rewardExpires;
                    var quote = new BookingQuote(ticketPrices.OrderBy(p => p.Key).ToArray(), addedCombos.OrderBy(p => p.ProductId)
                        .Select(p => new QuotedCombo(p.ProductId, p.Quantity, p.UnitPrice)).ToArray(),
                        pointsToRedeem, rewardDiscount, voucher.Code, reward?.MemberRewardId, pointDiscount, voucher.ProductDiscount);
                    attempt = WebPaymentService.NewAttempt(order.OrderId, "Booking", finalTotal, expires,
                        JsonSerializer.Serialize(req), JsonSerializer.Serialize(quote), nowUtc);
                    attempt.BookingPoints = pointsToRedeem;
                    attempt.BookingVoucherCode = voucher.Code;
                    attempt.BookingMemberRewardId = reward?.MemberRewardId;
                    WebPaymentService.Reserve(db, attempt, addedCombos);
                    order.Status = "PendingPayment";
                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                    return new(true, null, Payment: WebPaymentService.Checkout(attempt, order.OrderCode));
                }
                if (attempt is null || attempt.Amount != finalTotal || ticketDiscount < 0 ||
                    rewardFace + ticketDiscount + pointDiscount > ticketTotal)
                    return new(false, "Giá, ưu đãi hoặc ghế đã thay đổi. Cần đối soát giao dịch.");
                bankRef = $"VNPAY-SBX-{notification.TransactionNo}";
                if (await db.Orders.AnyAsync(o => o.BankReference == bankRef, ct))
                    return new(false, "Mã giao dịch đã được ghi nhận. Cần đối soát.");
                attempt.State = "Paid";
                attempt.GatewayReference = notification.TransactionNo;
            }
            else if (notification is not null)
            {
                return new(false, "Giá của đơn đã thay đổi. Cần đối soát giao dịch.");
            }

            if (voucher.Stored is { } issuedVoucher)
                issuedVoucher.UsedByOrderId = order.OrderId;
            if (addedCombos.Count > 0)
            {
                db.OrderProducts.AddRange(addedCombos);
                await db.SaveChangesAsync(ct);
            }
            string? payMethod = bankRef is null ? null : "VNPAY";

            order.Subtotal = subtotal;
            order.RewardDiscount = rewardDiscount;
            order.Status = "Paid";
            order.PaidAtUtc = nowUtc;
            order.PaymentMethod = payMethod;
            order.BankReference = bankRef;
            order.CashReceived = null;
            if (frozen is not null && pointsToRedeem > 0)
                await db.SaveChangesAsync(ct);

            // Issue real Tickets (compatible with POS Check-in QR scanner!)
            decimal remDisc = ticketDiscount + pointDiscount;
            var issuedTickets = new List<Ticket>();
            foreach (var seat in seats)
            {
                decimal face = ticketPrices[seat.SeatId];
                bool freeTicket = seat.SeatId == rewardSeatId;
                decimal disc = freeTicket ? 0 : Math.Min(face, remDisc);
                remDisc -= disc;

                var tk = new Ticket
                {
                    OrderId = order.OrderId,
                    ShowtimeId = order.ShowtimeId.Value,
                    SeatId = seat.SeatId,
                    MemberId = order.MemberId,
                    SeatCodeAtSale = seat.Seat.SeatCode,
                    SeatTypeAtSale = seat.SeatType,
                    FacePrice = face,
                    PosPointDiscount = disc,
                    MemberRewardId = freeTicket ? reward?.MemberRewardId : null,
                    TicketCode = $"VE-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
                    IssuedAtUtc = nowUtc
                };
                issuedTickets.Add(tk);
                db.Tickets.Add(tk);

                seat.HeldByOrderId = null;
                seat.HoldUntilUtc = null;
            }

            // Deduct concession stock via StockMovements
            if (addedCombos.Count > 0)
            {
                db.StockMovements.AddRange(addedCombos.Select(line => new StockMovement
                {
                    ProductId = line.ProductId,
                    OrderProductId = line.OrderProductId,
                    MovementType = "Sale",
                    QuantityDelta = -line.Quantity,
                    CreatedByUserId = userAccountId,
                    CreatedAtUtc = nowUtc
                }));
            }

            // Record point redemption & earned points via PointTransactions (SQL triggers update Members!)
            if (pointsToRedeem > 0)
            {
                db.PointTransactions.Add(new PointTransaction
                {
                    MemberId = order.MemberId!.Value,
                    OrderId = order.OrderId,
                    EntryType = "Redeem",
                    TierPointsDelta = 0,
                    SpendablePointsDelta = -pointsToRedeem,
                    Note = $"Giảm giá đơn vé trực tuyến {order.OrderCode}",
                    CreatedByUserId = userAccountId,
                    CreatedAtUtc = nowUtc
                });
            }

            var earned = PosMemberPolicy.Earn(ticketTotal - rewardFace - ticketDiscount - pointDiscount, order.Member.TierCode);
            if (earned.Tier > 0 || earned.Spendable > 0)
            {
                db.PointTransactions.Add(new PointTransaction
                {
                    MemberId = order.MemberId!.Value,
                    OrderId = order.OrderId,
                    EntryType = "Earn",
                    TierPointsDelta = Math.Max(1, earned.Tier),
                    SpendablePointsDelta = Math.Max(1, earned.Spendable),
                    Note = $"Tích điểm đặt vé trực tuyến {order.OrderCode}",
                    CreatedByUserId = userAccountId,
                    CreatedAtUtc = nowUtc
                });
            }

            await db.SaveChangesAsync(ct);

            // Auto-promote member tier (Silver -> Gold -> Diamond) matching POS policy
            if (earned.Tier > 0)
            {
                string nextTier = PosMemberPolicy.TierFor(order.Member.TierPoints + earned.Tier);
                if ((nextTier == "Diamond" && order.Member.TierCode != "Diamond") ||
                    (nextTier == "Gold" && order.Member.TierCode == "Silver"))
                {
                    await db.Members.Where(m => m.MemberId == order.MemberId!.Value)
                        .ExecuteUpdateAsync(u => u.SetProperty(m => m.TierCode, nextTier), ct);
                }
            }

            await tx.CommitAsync(ct);
            ticketMail.TicketsIssued(order.OrderId);

            var local = ToLocal(order.Showtime.StartsAtUtc);
            var receipt = new CustomerBookingReceiptDto(
                order.OrderId,
                order.OrderCode,
                issuedTickets[0].TicketCode,
                order.Showtime.Movie.Title,
                order.Showtime.FormatCode,
                order.Showtime.Auditorium.AuditoriumName,
                local.ToString("HH:mm"),
                local.ToString("dd/MM/yyyy"),
                issuedTickets.Select(t => t.SeatCodeAtSale).ToArray(),
                addedCombos.Select(c => new CustomerTicketComboDto(c.ProductNameAtSale, c.Quantity)).ToArray(),
                subtotal,
                rewardDiscount,
                finalTotal,
                earned.Spendable,
                payMethod ?? "Điểm thưởng",
                "Hợp lệ · Chưa check-in",
                issuedTickets.Select(t => new CustomerIssuedTicketItemDto(
                    t.TicketId, t.TicketCode, t.QrToken, t.SeatCodeAtSale, t.SeatTypeAtSale, t.FacePrice)).ToArray(),
                OrderTicketQr.Create(issuedTickets.Select(t => t.QrToken)));

            return new(true, null, receipt);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private sealed record VoucherQuote(string? Code = null, decimal TicketDiscount = 0,
        decimal ProductDiscount = 0, CustomerVoucher? Stored = null, string? Error = null);

    private sealed record BookingQuote(KeyValuePair<int, decimal>[] Seats, QuotedCombo[] Combos,
        long Points, decimal Discount, string? Voucher, int? MemberRewardId, decimal? PointDiscount = null,
        decimal? ProductDiscount = null);

    private sealed record QuotedCombo(int ProductId, int Quantity, decimal UnitPrice);

    private async Task<VoucherQuote> LoadHeldVoucherAsync(Order order, BookingQuote quote, List<OrderProduct> products, CancellationToken ct)
    {
        if (quote.Voucher is null or "COUPLE110" or "NEWMEM50" or "U22GALAXY")
            return new(quote.Voucher);
        var stored = await db.CustomerVouchers.SingleOrDefaultAsync(v => v.Code == quote.Voucher &&
            v.MemberId == order.MemberId && v.UsedByOrderId == null, ct);
        if (stored is null)
            return new(Error: "Mã đổi thưởng đã thay đổi. Cần đối soát giao dịch.");
        // Pending bookings created before migration 16 did not persist the concession discount separately.
        decimal productDiscount = quote.ProductDiscount ?? (stored.RewardCode == CustomerRewards.Combo
            ? await GetComboVoucherDiscountAsync(products, ct) : 0);
        return new(quote.Voucher, ProductDiscount: productDiscount, Stored: stored);
    }

    private async Task<VoucherQuote> QuoteVoucherAsync(Order order, string? rawCode, IEnumerable<decimal> faces,
        CustomerComboChoiceDto[] choices, List<OrderProduct> products, DateTime now, CancellationToken ct)
    {
        string? code = rawCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code))
            return new();
        var prices = faces.ToArray();
        if (code == "COUPLE110")
        {
            var ids = choices.Select(c => c.ProductId).ToArray();
            bool eligible = prices.Length >= 2 || await db.Products.AnyAsync(p =>
                ids.Contains(p.ProductId) && p.CategoryCode == "Combo", ct);
            return eligible ? new(code, 25_000) : new(Error: "Mã COUPLE110 cần ít nhất hai ghế hoặc một combo.");
        }
        if (code == "NEWMEM50")
        {
            bool hasPreviousOrder = await db.Orders.AnyAsync(o => o.OrderId != order.OrderId &&
                o.MemberId == order.MemberId && o.PaidAtUtc != null && !o.PaymentNeedsReview &&
                // Rạp hủy suất hoặc khóa ghế thì đơn đó không tính, khách được dùng lại mã.
                !o.RefundRequests.Any(r => r.IsDisruption && r.Status != "Rejected" && r.Status != "Expired"), ct);
            if (!hasPreviousOrder)
                hasPreviousOrder = await LoyaltyReservations.WebBookings(db, order.Member.MemberId, order.OrderId, now)
                    .AnyAsync(p => p.BookingVoucherCode == "NEWMEM50", ct);
            return hasPreviousOrder ? new(Error: "Mã NEWMEM50 dành cho đơn đầu tiên của hội viên.") : new(code, 30_000);
        }
        if (code == "U22GALAXY")
        {
            var today = ReportService.LocalDate(order.Showtime.StartsAtUtc);
            bool eligible = order.Showtime.FormatCode == "2D" && order.Member.BirthDate is { } birth &&
                birth <= today && birth > today.AddYears(-22);
            return eligible ? new(code, 20_000) : new(Error: "Cần hồ sơ dưới 22 tuổi và suất 2D để dùng mã U22GALAXY.");
        }

        if (await LoyaltyReservations.WebBookings(db, order.Member.MemberId, order.OrderId, now)
            .AnyAsync(p => p.BookingVoucherCode == code, ct))
            return new(Error: "Mã đổi thưởng đang được giữ cho một giao dịch khác.");
        var stored = await db.CustomerVouchers.SingleOrDefaultAsync(v =>
            v.Code == code && v.MemberId == order.MemberId && v.UsedByOrderId == null, ct);
        if (stored is null)
            return new(Error: "Mã không hợp lệ, đã dùng hoặc không thuộc tài khoản này.");

        if (stored.RewardCode == CustomerRewards.FreeTicket && order.Showtime.FormatCode == "2D")
            return new(code, prices.Max(), Stored: stored);
        if (stored.RewardCode == CustomerRewards.Voucher)
            return new(code, CustomerRewards.VoucherAmount, Stored: stored);
        if (stored.RewardCode == CustomerRewards.Combo)
        {
            decimal productDiscount = await GetComboVoucherDiscountAsync(products, ct);
            if (productDiscount > 0)
                return new(code, ProductDiscount: productDiscount, Stored: stored);
            return new(Error: "Hãy chọn Combo đôi để dùng mã đổi thưởng.");
        }
        return new(Error: "Mã vé miễn phí chỉ áp dụng cho suất 2D.");
    }

    private async Task<decimal> GetComboVoucherDiscountAsync(List<OrderProduct> products, CancellationToken ct)
    {
        var ids = products.Select(p => p.ProductId).ToArray();
        var comboId = await db.Products.Where(p => ids.Contains(p.ProductId)).ComboProducts()
            .OrderBy(p => p.ProductId).Select(p => (int?)p.ProductId).FirstOrDefaultAsync(ct);
        return comboId is int id ? products.Single(p => p.ProductId == id).UnitPrice : 0;
    }

    private async Task ReleaseDraftHoldsForMemberAsync(int memberId, int showtimeId, int? specificOrderId, CancellationToken ct)
    {
        var query = db.Orders
            .Where(o => o.MemberId == memberId && o.ShowtimeId == showtimeId && o.SalesChannel == "Web" && o.Status == "Draft");
        if (specificOrderId is int id && id > 0)
            query = query.Where(o => o.OrderId == id || o.CreatedAtUtc < DateTime.UtcNow.AddMinutes(-DefaultHoldMinutes));

        var drafts = await query.ToListAsync(ct);

        if (drafts.Count == 0) return;

        int[] draftIds = drafts.Select(d => d.OrderId).ToArray();
        var seats = await db.ShowtimeSeats
            .Where(s => s.ShowtimeId == showtimeId && s.HeldByOrderId != null && draftIds.Contains(s.HeldByOrderId.Value))
            .ToListAsync(ct);

        foreach (var s in seats)
        {
            s.HeldByOrderId = null;
            s.HoldUntilUtc = null;
        }
        foreach (var d in drafts)
        {
            d.Status = "Cancelled";
        }
        await db.SaveChangesAsync(ct);
    }

    private static decimal DefaultPrice(string seatType) => seatType switch
    {
        "VIP" => 110000m,
        "Sweetbox" => 220000m,
        _ => 90000m
    };

    private static DateTimeOffset ToLocal(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset);
}
