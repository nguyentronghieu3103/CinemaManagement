using System.Data;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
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
    int SalesCutoffMinutes = 0);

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
    string? VoucherCode = null);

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
    IReadOnlyList<CustomerIssuedTicketItemDto> Tickets);

public sealed record CustomerBookingResult<T>(
    bool Ok,
    string? Error = null,
    T? Data = default);

public sealed class CustomerBookingService(
    CinemaDbContext db,
    PosShowtimeService posShowtimes,
    PosConcessionService posConcessions,
    CustomerSettingsService settingsService)
{
    private const int DefaultHoldMinutes = 10;
    private static readonly Dictionary<string, decimal> WebVouchers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["COUPLE110"] = 25000m,
        ["U22GALAXY"] = 20000m,
        ["NEWMEM50"] = 30000m
    };

    public async Task<CustomerBookingInitDto?> GetBookingInitAsync(int showtimeId, CancellationToken ct = default)
    {
        DateTime nowUtc = DateTime.UtcNow;
        var showtime = await db.Showtimes.AsNoTracking()
            .Where(s => s.ShowtimeId == showtimeId && s.SalesStatus == "OnSale" && s.StartsAtUtc > nowUtc && s.Auditorium.IsActive)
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

        var seats = seatMap.Seats
            .OrderBy(s => s.Row)
            .ThenBy(s => s.Column)
            .Select(s => new CustomerSeatDto(
                s.SeatId,
                s.Code,
                s.Row,
                s.Column,
                s.SeatType,
                s.Availability.ToString(),
                s.Price ?? DefaultPrice(s.SeatType)))
            .ToArray();

        var concessionItems = await posConcessions.Catalog(nowUtc).ToListAsync(ct);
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

        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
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
            settings.SalesCutoffMinutes);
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
            .FirstOrDefaultAsync(m => m.UserAccountId == userAccountId && m.IsActive, ct);
        if (member is null)
            return new(false, "Vui lòng đăng nhập tài khoản hội viên để giữ ghế và đặt vé.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Showtime:{req.ShowtimeId}", ct);

            var settings = await settingsService.GetEffectiveSettingsAsync(ct);
            int holdMinutes = settings.SeatHoldMinutes > 0 ? settings.SeatHoldMinutes : DefaultHoldMinutes;

            DateTime nowUtc = DateTime.UtcNow;
            var showtime = await db.Showtimes.AsNoTracking()
                .Where(s => s.ShowtimeId == req.ShowtimeId && s.SalesStatus == "OnSale" && s.StartsAtUtc > nowUtc && s.Auditorium.IsActive)
                .Select(s => new { s.ShowtimeId, s.StartsAtUtc, s.FormatCode })
                .SingleOrDefaultAsync(ct);

            if (showtime is null)
                return new(false, "Suất chiếu đã đóng bán hoặc không tồn tại.");

            if (settings.SalesCutoffMinutes > 0 && showtime.StartsAtUtc <= nowUtc.AddMinutes(settings.SalesCutoffMinutes))
                return new(false, $"Suất chiếu đã ngừng bán vé trực tuyến (đóng bán trước giờ chiếu {settings.SalesCutoffMinutes} phút).");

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
                Math.Min(holdEnd.Ticks, showtime.StartsAtUtc.Ticks) / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond,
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
        return true;
    }

    public async Task<CustomerBookingResult<CustomerBookingReceiptDto>> ConfirmBookingAsync(
        int userAccountId,
        CustomerConfirmBookingRequest req,
        CancellationToken ct = default)
    {
        if (req.OrderId <= 0)
            return new(false, "Chưa có lượt giữ ghế hợp lệ. Vui lòng chọn lại ghế.");

        string method = string.Equals(req.PaymentMethod, "VNPAY", StringComparison.OrdinalIgnoreCase)
            ? "VNPAY"
            : "VietQR";

        var comboChoices = (req.Combos ?? [])
            .Where(c => c is not null && c.ProductId > 0 && c.Quantity > 0)
            .GroupBy(c => c.ProductId)
            .Select(g => new CustomerComboChoiceDto(g.Key, Math.Min(10, g.Sum(x => x.Quantity))))
            .ToArray();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var order = await db.Orders
                .Include(o => o.Showtime).ThenInclude(s => s.Movie)
                .Include(o => o.Showtime).ThenInclude(s => s.Auditorium)
                .Include(o => o.Member)
                .FirstOrDefaultAsync(o => o.OrderId == req.OrderId && o.CreatedByUserId == userAccountId && o.SalesChannel == "Web", ct);

            if (order is null || order.ShowtimeId is null || order.Member is null)
                return new(false, "Không tìm thấy đơn giữ ghế.");

            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Showtime:{order.ShowtimeId.Value}", ct);
            if (comboChoices.Length > 0)
                await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{order.MemberId!.Value}", ct);
            await db.Entry(order.Member).ReloadAsync(ct);

            if (order.Status == "Paid")
                return new(false, "Đơn hàng này đã được thanh toán trước đó.");
            if (order.Status != "Draft")
                return new(false, "Đơn giữ ghế đã bị hủy hoặc hết hạn.");

            DateTime nowUtc = DateTime.UtcNow;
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

            var prices = await PosTicketPricing.GetAsync(db, order.ShowtimeId.Value, order.Showtime.FormatCode, order.Showtime.StartsAtUtc, ct);
            decimal ticketTotal = seats.Sum(s => prices.TryGetValue(s.SeatType, out var p) ? p : DefaultPrice(s.SeatType));

            // Validate & attach combos
            var addedCombos = new List<OrderProduct>();
            decimal comboTotal = 0;
            if (comboChoices.Length > 0)
            {
                int[] prodIds = comboChoices.Select(c => c.ProductId).ToArray();
                var catalog = await posConcessions.Catalog(nowUtc, prodIds).ToDictionaryAsync(p => p.ProductId, ct);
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
                        UnitPrice = prod.Price
                    };
                    addedCombos.Add(line);
                    comboTotal += prod.Price * choice.Quantity;
                }
                db.OrderProducts.AddRange(addedCombos);
                await db.SaveChangesAsync(ct);
            }

            decimal subtotal = ticketTotal + comboTotal;

            // Server-validated voucher + optional loyalty point discount (capped at ticketTotal to comply with SQL constraints)
            decimal voucherDiscount = 0;
            if (!string.IsNullOrWhiteSpace(req.VoucherCode) && WebVouchers.TryGetValue(req.VoucherCode.Trim(), out decimal vAmt))
            {
                voucherDiscount = Math.Min(vAmt, ticketTotal);
            }

            long pointsToRedeem = 0;
            decimal pointDiscount = 0;
            if (req.UsePoints && order.Member.SpendablePoints > 0)
            {
                decimal remainingTicketForPoints = Math.Max(0, ticketTotal - voucherDiscount);
                long maxRedeemable = Math.Min(40, order.Member.SpendablePoints);
                long maxByTicket = (long)(remainingTicketForPoints / 1000m);
                pointsToRedeem = Math.Min(maxRedeemable, maxByTicket);
                pointDiscount = pointsToRedeem * 1000m;
            }

            decimal rewardDiscount = Math.Min(ticketTotal, voucherDiscount + pointDiscount);
            decimal finalTotal = Math.Max(0, subtotal - rewardDiscount);
            string? bankRef = finalTotal > 0 ? $"WEB-{method}-{Guid.NewGuid():N}"[..32].ToUpperInvariant() : null;
            string? payMethod = finalTotal > 0 ? method : null;

            order.Subtotal = subtotal;
            order.RewardDiscount = rewardDiscount;
            order.Status = "Paid";
            order.PaidAtUtc = nowUtc;
            order.PaymentMethod = payMethod;
            order.BankReference = bankRef;
            order.CashReceived = null;

            // Issue real Tickets (compatible with POS Check-in QR scanner!)
            decimal remDisc = rewardDiscount;
            var issuedTickets = new List<Ticket>();
            foreach (var seat in seats)
            {
                decimal face = prices.TryGetValue(seat.SeatType, out var p) ? p : DefaultPrice(seat.SeatType);
                decimal disc = Math.Min(face, remDisc);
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

            var earned = PosMemberPolicy.Earn(ticketTotal - rewardDiscount, order.Member.TierCode);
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
                    t.TicketId, t.TicketCode, t.QrToken, t.SeatCodeAtSale, t.SeatTypeAtSale, t.FacePrice)).ToArray());

            return new(true, null, receipt);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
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
