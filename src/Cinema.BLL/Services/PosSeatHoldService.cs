using System.Data;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class PosSeatHoldService(CinemaDbContext db, PosShowtimeService showtimes, PosConcessionService concessions,
    CustomerSettingsService settingsService)
{
    public async Task<PosHoldResult> HoldAsync(int employeeId, int showtimeId, Guid draftKey,
        PosSeatHoldRequest request, CancellationToken ct)
    {
        var products = request.Concessions ?? [];
        if (draftKey == Guid.Empty || request.Seats is not { Count: > 0 } ||
            request.Seats.Any(seat => seat is null || seat.SeatId <= 0 || seat.ExpectedPrice < 0) ||
            request.Seats.Select(seat => seat.SeatId).Distinct().Count() != request.Seats.Count ||
            products.Any(item => item is null || item.ProductId <= 0 || item.Quantity <= 0 || item.ExpectedPrice < 0) ||
            products.Select(item => item.ProductId).Distinct().Count() != products.Count)
        {
            return new(PosHoldFailure.InvalidSelection);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await PosShiftService.LockEmployeeAsync(db, employeeId, ct);
        if (products.Count > 0 || request.PreviousDraftKey.HasValue)
            await LockResourceAsync("Cinema.Pos.Concessions", ct);
        await LockShowtimeAsync(showtimeId, ct);

        DateTime now = DateTime.UtcNow;
        var settings = await settingsService.GetEffectiveSettingsAsync(ct);
        var showtime = await db.Showtimes.AsNoTracking().ForSaleAt(db, now).Where(show => show.ShowtimeId == showtimeId)
            .Select(show => new { show.StartsAtUtc, show.FormatCode }).SingleOrDefaultAsync(ct);
        if (showtime is null)
            return new(PosHoldFailure.ShowtimeClosed);

        int? shiftId = await db.Shifts.Where(shift => shift.EmployeeUserId == employeeId && shift.Status == "Open")
            .Select(shift => (int?)shift.ShiftId).SingleOrDefaultAsync(ct);
        if (shiftId is null)
            return new(PosHoldFailure.NoOpenShift);

        string orderCode = OrderCode(draftKey);
        var order = await db.Orders.Where(existing => existing.OrderCode == orderCode)
            .Select(existing => new { existing.OrderId, existing.CreatedByUserId, existing.ShowtimeId,
                existing.ShiftId, existing.SalesChannel, existing.Status, existing.Subtotal }).SingleOrDefaultAsync(ct);
        if (order is not null && (order.CreatedByUserId != employeeId || order.ShowtimeId != showtimeId ||
            order.ShiftId != shiftId || order.SalesChannel != "POS" || order.Status != "Draft"))
        {
            return new(PosHoldFailure.DraftUnavailable);
        }

        bool replacing = order is null && request.PreviousDraftKey.HasValue;
        if (replacing)
        {
            string previousCode = OrderCode(request.PreviousDraftKey!.Value);
            order = await db.Orders.Where(o => o.OrderCode == previousCode && o.CreatedByUserId == employeeId &&
                    o.ShowtimeId == showtimeId && o.ShiftId == shiftId && o.SalesChannel == "POS" && o.Status == "Draft")
                .Select(o => new { o.OrderId, o.CreatedByUserId, o.ShowtimeId, o.ShiftId, o.SalesChannel, o.Status, o.Subtotal })
                .SingleOrDefaultAsync(ct);
            if (order is null || (await PosCheckoutService.HasVnpaySchemaAsync(db, ct) &&
                await db.PosVnpayPayments.AnyAsync(a => a.OrderId == order.OrderId && a.State != "Failed", ct)))
                return new(PosHoldFailure.DraftUnavailable);
            if (await PosCheckoutService.HasDemoSchemaAsync(db, ct) &&
                await db.PosDemoPayments.AnyAsync(a => a.OrderId == order.OrderId && !a.Cancelled && a.ExpiresAtUtc > now, ct))
                return new(PosHoldFailure.DraftUnavailable);
        }

        var seatIds = request.Seats.Select(seat => seat.SeatId).ToArray();
        var seats = await db.ShowtimeSeats.Include(seat => seat.Seat)
            .Where(seat => seat.ShowtimeId == showtimeId && seatIds.Contains(seat.SeatId)).ToListAsync(ct);
        var sold = await db.Tickets.Where(ticket => ticket.ShowtimeId == showtimeId &&
            ticket.CancelledAtUtc == null && seatIds.Contains(ticket.SeatId)).Select(ticket => ticket.SeatId).ToListAsync(ct);

        DateTime expires;
        if (order is not null)
        {
            // A repeated request may recover its own intact hold, without extending time or changing seats.
            var reserved = await db.ShowtimeSeats.Where(seat => seat.ShowtimeId == showtimeId &&
                seat.HeldByOrderId == order.OrderId && seat.HoldUntilUtc > now)
                .Select(seat => new { seat.SeatId, seat.HoldUntilUtc }).ToListAsync(ct);
            if (reserved.Count == 0)
                return new(PosHoldFailure.HoldExpired);
            if (reserved.Count != seatIds.Length || reserved.Any(seat => !seatIds.Contains(seat.SeatId)))
                return new(PosHoldFailure.DraftUnavailable);

            expires = reserved.Min(seat => seat.HoldUntilUtc!.Value);
        }
        else
        {
            DateTime holdEnd = now.AddMinutes(settings.SeatHoldMinutes);
            DateTime saleEnd = showtime.StartsAtUtc.AddMinutes(-settings.SalesCutoffMinutes);
            expires = new DateTime(Math.Min(holdEnd.Ticks, saleEnd.Ticks) /
                TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        }

        var choicesById = request.Seats.ToDictionary(choice => choice.SeatId);
        if (seats.Any(seat => choicesById[seat.SeatId].ExpectedSeatType is { } type && type != seat.SeatType))
            return new(PosHoldFailure.SeatLayoutChanged);
        var unavailable = seatIds.Except(seats.Where(seat => !seat.IsBlocked && seat.Seat.IsActive &&
            !sold.Contains(seat.SeatId) && (seat.HoldUntilUtc <= now || seat.HoldUntilUtc is null ||
                order is not null && seat.HeldByOrderId == order.OrderId)).Select(seat => seat.SeatId)).ToArray();
        if (unavailable.Length > 0)
            return new(PosHoldFailure.SeatsUnavailable, SeatIds: unavailable);

        if (order is null)
        {
            var map = await showtimes.GetSeatMapAsync(showtimeId, ct);
            if (map is null)
                return new(PosHoldFailure.ShowtimeClosed);

            var gaps = PosSeatSelectionRules.FindGaps(map.Seats, seatIds.ToHashSet());
            if (gaps.Count > 0)
                return new(PosHoldFailure.SeatGap, SeatIds: gaps.Select(seat => seat.SeatId).ToArray());
        }

        var prices = await PosTicketPricing.GetAsync(db, showtimeId, showtime.FormatCode, showtime.StartsAtUtc, ct);
        var unpriced = seats.Where(seat => !prices.ContainsKey(seat.SeatType)).Select(seat => seat.SeatId).ToArray();
        if (unpriced.Length > 0)
            return new(PosHoldFailure.PriceMissing, SeatIds: unpriced);

        var quoted = seats.OrderBy(seat => seat.SeatId)
            .Select(seat => new PosSeatChoice(seat.SeatId, prices[seat.SeatType])).ToArray();
        decimal ticketSubtotal = quoted.Sum(seat => seat.ExpectedPrice);
        if (quoted.Any(seat => choicesById[seat.SeatId].ExpectedPrice != seat.ExpectedPrice))
        {
            return new(PosHoldFailure.PriceChanged);
        }

        // Transfer the same seats and expiry atomically. Rollback restores the old cart on any failure.
        if (replacing && order is not null)
        {
            await db.Orders.Where(o => o.OrderId == order.OrderId)
                .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, "Cancelled"), ct);
            order = null;
        }

        IReadOnlyList<PosConcessionLine> lines = [];
        if (order is not null)
        {
            lines = await db.OrderProducts.Where(line => line.OrderId == order.OrderId)
                .OrderBy(line => line.ProductId).Select(line => new PosConcessionLine(
                    line.ProductId, line.ProductNameAtSale, line.Quantity, line.UnitPrice)).ToListAsync(ct);
            if (!lines.Select(line => new PosConcessionChoice(line.ProductId, line.Quantity, line.UnitPrice))
                .SequenceEqual(products.OrderBy(product => product.ProductId)))
            {
                return new(PosHoldFailure.DraftUnavailable);
            }
        }
        else if (products.Count > 0)
        {
            var ids = products.Select(product => product.ProductId).ToArray();
            var catalog = (await concessions.Catalog(now, SaleChannel.Pos, ids).ToListAsync(ct)).ToDictionary(product => product.ProductId);
            if (products.Any(choice => !catalog.TryGetValue(choice.ProductId, out var item) || choice.Quantity > item.AvailableQuantity))
                return new(PosHoldFailure.ProductUnavailable);
            if (products.Any(choice => catalog[choice.ProductId].Price != choice.ExpectedPrice))
                return new(PosHoldFailure.ProductPriceChanged);

            lines = products.OrderBy(choice => choice.ProductId).Select(choice => new PosConcessionLine(
                choice.ProductId, catalog[choice.ProductId].Name, choice.Quantity, catalog[choice.ProductId].Price)).ToArray();
        }

        const decimal maxOrderAmount = 9999999999999999999m;
        decimal subtotal = ticketSubtotal;
        foreach (var line in lines)
        {
            decimal amount = line.UnitPrice * line.Quantity;
            if (amount > maxOrderAmount - subtotal)
                return new(PosHoldFailure.InvalidSelection);

            subtotal += amount;
        }

        if (subtotal > maxOrderAmount)
            return new(PosHoldFailure.InvalidSelection);

        if (order is not null && order.Subtotal != subtotal)
            return new(PosHoldFailure.PriceChanged);

        int orderId;
        if (order is null)
        {
            // EF's alternate key models MemberId as required; SQL allows memberless POS orders.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.Orders (OrderCode, ShowtimeId, CreatedByUserId, ShiftId, SalesChannel, Status, Subtotal, CreatedAtUtc)
                VALUES ({orderCode}, {showtimeId}, {employeeId}, {shiftId.Value}, 'POS', 'Draft', {subtotal}, {now});
                """, ct);
            orderId = await db.Orders.Where(existing => existing.OrderCode == orderCode)
                .Select(existing => existing.OrderId).SingleAsync(ct);

            foreach (var seat in seats)
            {
                seat.HeldByOrderId = orderId;
                seat.HoldUntilUtc = expires;
            }

            db.OrderProducts.AddRange(lines.Select(line => new OrderProduct
            {
                OrderId = orderId, ProductId = line.ProductId, ProductNameAtSale = line.Name,
                Quantity = line.Quantity, UnitPrice = line.UnitPrice
            }));

            await db.SaveChangesAsync(ct);
        }
        else
        {
            orderId = order.OrderId;
        }

        await transaction.CommitAsync(ct);
        return new(PosHoldFailure.None, new PosSeatHold(orderId, orderCode,
            new DateTimeOffset(expires, TimeSpan.Zero), quoted, ticketSubtotal, lines));
    }

    public async Task<bool> ReleaseAsync(int employeeId, int showtimeId, Guid draftKey, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await PosShiftService.LockEmployeeAsync(db, employeeId, ct);
        await LockShowtimeAsync(showtimeId, ct);

        string orderCode = OrderCode(draftKey);
        var ownedOrders = db.Orders.Where(existing => existing.OrderCode == orderCode &&
            existing.CreatedByUserId == employeeId && existing.ShowtimeId == showtimeId &&
            existing.SalesChannel == "POS");
        var drafts = ownedOrders.Where(existing => existing.Status == "Draft");
        int? orderId = await drafts.Select(order => (int?)order.OrderId).SingleOrDefaultAsync(ct);
        if (orderId is null)
            return !await ownedOrders.AnyAsync(existing => existing.Status == "Paid", ct);

        if (await PosCheckoutService.HasVnpaySchemaAsync(db, ct) &&
            await db.PosVnpayPayments.AnyAsync(payment => payment.OrderId == orderId &&
                payment.State == "Waiting" && payment.ExpiresAtUtc > DateTime.UtcNow, ct))
            throw new PosPaymentException("vnpay_pending", "Đơn đang chờ kết quả VNPAY. Chưa thể nhả ghế.");

        await db.ShowtimeSeats.Where(seat => seat.ShowtimeId == showtimeId && seat.HeldByOrderId == orderId)
            .ExecuteUpdateAsync(set => set.SetProperty(seat => seat.HeldByOrderId, (int?)null)
                .SetProperty(seat => seat.HoldUntilUtc, (DateTime?)null), ct);
        await drafts.ExecuteUpdateAsync(set => set.SetProperty(order => order.Status, "Cancelled"), ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private Task LockShowtimeAsync(int showtimeId, CancellationToken ct) =>
        LockResourceAsync($"Cinema.SeatAvailability:{showtimeId}", ct);

    private Task LockResourceAsync(string resource, CancellationToken ct) => LockResourceAsync(db, resource, ct);

    internal static Task LockResourceAsync(CinemaDbContext database, string resource, CancellationToken ct) =>
        database.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @lockResult < 0 THROW 51201, N'Could not lock showtime seats.', 1;
            """, ct);

    private static string OrderCode(Guid draftKey) => $"POS-{draftKey:N}";
}

public sealed record PosHoldResult(PosHoldFailure Failure, PosSeatHold? Hold = null, IReadOnlyList<int>? SeatIds = null);

public enum PosHoldFailure
{
    None,
    InvalidSelection,
    ShowtimeClosed,
    NoOpenShift,
    DraftUnavailable,
    HoldExpired,
    SeatsUnavailable,
    SeatLayoutChanged,
    PriceMissing,
    PriceChanged,
    SeatGap,
    ProductUnavailable,
    ProductPriceChanged
}
