using System.Data;
using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cinema.BLL.Services;

public sealed partial class PosCheckoutService(CinemaDbContext db, PosConcessionService concessions, ITicketMailQueue ticketMail)
{
    private IQueryable<Order> OrderForPos(int orderId) => db.Orders.Where(order =>
        order.OrderId == orderId && order.SalesChannel == "POS");

    private Task<CheckoutOrder?> ReadOrderAsync(int orderId, CancellationToken ct)
    {
        var showtimesOnSale = db.Showtimes.ForSaleAt(db, DateTime.UtcNow);
        return (from order in OrderForPos(orderId)
         join member in db.Members on order.MemberId equals (int?)member.MemberId into members
         from member in members.DefaultIfEmpty()
         join showtime in db.Showtimes on order.ShowtimeId equals (int?)showtime.ShowtimeId into orderShowtimes
         from showtime in orderShowtimes.DefaultIfEmpty()
         select new CheckoutOrder(order.OrderId, order.OrderCode, order.CreatedByUserId, order.ShiftId, order.CreatedAtUtc,
             showtime == null ? null : (int?)showtime.ShowtimeId, showtime == null ? null : showtime.FormatCode,
             showtime == null ? null : (DateTime?)showtime.StartsAtUtc, showtime == null ? null : showtime.SalesStatus,
             showtimesOnSale.Any(s => s.ShowtimeId == order.ShowtimeId),
             order.Status, order.TotalAmount ?? 0, order.Subtotal, (int?)member.MemberId, order.PaymentMethod,
             order.PaidAtUtc, order.CashReceived, order.BankReference)).SingleOrDefaultAsync(ct);
    }

    public async Task<PosMember?> FindMemberAsync(string phone, CancellationToken ct)
    {
        var member = await db.Members.AsNoTracking().SingleOrDefaultAsync(member => member.Phone == phone, ct);
        if (member is null)
            return null;
        if (!member.IsActive)
            throw new PosPaymentException("member_inactive", PosMemberService.InactiveMessage);
        var reservedRewards = LoyaltyReservations.ReservedRewards(db, member.MemberId, null, DateTime.UtcNow);
        return new(member.MemberId, member.MemberCode, member.FullName, member.TierCode,
            await LoyaltyReservations.AvailablePointsAsync(db, member, null, ct),
            await db.MemberRewards.CountAsync(reward => reward.MemberId == member.MemberId && reward.Status == "Available" &&
                (reward.ExpiresAtUtc == null || reward.ExpiresAtUtc > DateTime.UtcNow) &&
                !reservedRewards.Contains(reward.MemberRewardId), ct));
    }

    public async Task<PosPaidSale> PayCashAsync(int employeeId, int orderId, PosCashPayment payment,
        bool demoEnabled, CancellationToken ct)
    {
        await using var transaction = await LockOrderAsync(orderId, ct);
        var order = await RequireOrderAsync(orderId, employeeId, ct);
        if (order.Status == "Paid" && order.BankReference is null && order.MemberId == payment.MemberId &&
            (order.CashReceived == payment.CashReceived || (order.Total == 0 && payment.CashReceived == 0)) &&
            await MatchesCashRetryAsync(order, payment, ct))
            return await ReadSaleAsync(order, ct);

        if (payment.CashReceived < 0 ||
            payment.CashReceived != decimal.Truncate(payment.CashReceived) ||
            payment.CashReceived > 9_999_999_999_999_999_999m)
            throw new PosPaymentException("invalid_cash", "Số tiền khách đưa không hợp lệ hoặc chưa đủ.");

        if (demoEnabled && await HasDemoSchemaAsync(ct) && await db.PosDemoPayments.AnyAsync(item => item.OrderId == orderId &&
                !item.Cancelled && item.ExpiresAtUtc > DateTime.UtcNow, ct))
            throw new PosPaymentException("qr_pending", "Hãy hủy mã QR trước khi thu tiền mặt.");

        await EnsureNoVnpayPaymentAsync(orderId, ct);
        await CompleteAsync(order, payment.MemberId, payment.Seats, payment.PointsToRedeem, payment.CashReceived, null, ct,
            useFreeTicket: payment.UseFreeTicket);
        var sale = await ReadSaleAsync(await RequireOrderAsync(orderId, employeeId, ct), ct);
        await transaction.CommitAsync(ct);
        QueueMemberTicketEmail(order, payment.MemberId);
        return sale;
    }

    public async Task<PosDemoCheckout> StartDemoAsync(int employeeId, int orderId, PosQrPayment payment,
        CancellationToken ct)
    {
        if (!await HasDemoSchemaAsync(ct))
            throw new PosPaymentException("demo_schema_missing", "Cần chạy script 08_Add_Pos_Demo_Payments.sql.");

        await using var transaction = await LockOrderAsync(orderId, ct);
        var order = await RequireOrderAsync(orderId, employeeId, ct);
        await EnsureNoVnpayPaymentAsync(orderId, ct);
        var quote = await ValidateAsync(order, payment.MemberId, payment.Seats, payment.PointsToRedeem, ct, payment.UseFreeTicket);
        decimal amount = order.Subtotal - quote.Discount;
        if (amount <= 0)
            throw new PosPaymentException("zero_total", "Đơn không cần thu tiền. Chọn Tiền mặt và xác nhận.");
        var attempt = await db.PosDemoPayments.SingleOrDefaultAsync(item => item.OrderId == orderId, ct);
        if (attempt is null)
        {
            attempt = new PosDemoPayment { OrderId = orderId };
            db.PosDemoPayments.Add(attempt);
        }

        attempt.AttemptId = Guid.NewGuid();
        attempt.MemberId = payment.MemberId;
        attempt.MemberRewardId = quote.MemberRewardId;
        attempt.FreeTicketDiscount = quote.FreeTicketDiscount;
        attempt.ExpiresAtUtc = quote.ExpiresAtUtc;
        attempt.Amount = amount;
        attempt.SeatsJson = JsonSerializer.Serialize(payment.Seats);
        attempt.Cancelled = false;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(attempt.AttemptId, order.Code, amount, "Waiting");
    }

    public async Task<PosPaymentStatus> CancelDemoAsync(int employeeId, int orderId, CancellationToken ct)
    {
        await using var transaction = await LockOrderAsync(orderId, ct);
        var order = await RequireOrderAsync(orderId, employeeId, ct);
        if (order.Status == "Paid")
            return new("Paid", await ReadSaleAsync(order, ct));

        if (await HasDemoSchemaAsync(ct))
            await db.PosDemoPayments.Where(item => item.OrderId == orderId && !item.Cancelled)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Cancelled, true), ct);
        await transaction.CommitAsync(ct);
        return new(order.Status == "Draft" ? "Waiting" : "Cancelled");
    }

    public async Task<PosDemoCheckout?> ReadDemoAsync(Guid attemptId, CancellationToken ct)
    {
        if (!await HasDemoSchemaAsync(ct))
            return null;
        var attempt = await db.PosDemoPayments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AttemptId == attemptId, ct);
        if (attempt is null)
            return null;

        var order = await RequireOrderAsync(attempt.OrderId, null, ct);
        return new(attemptId, order.Code, attempt.Amount, DemoState(order, attempt));
    }

    public async Task<PosDemoCheckout?> ConfirmDemoAsync(Guid attemptId, CancellationToken ct)
    {
        if (!await HasDemoSchemaAsync(ct))
            return null;
        int? orderId = await db.PosDemoPayments.Where(item => item.AttemptId == attemptId)
            .Select(item => (int?)item.OrderId).SingleOrDefaultAsync(ct);
        if (orderId is null)
            return null;

        await using var transaction = await LockOrderAsync(orderId.Value, ct);
        var attempt = await db.PosDemoPayments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AttemptId == attemptId, ct);
        if (attempt is null)
            return null;

        var order = await RequireOrderAsync(orderId.Value, null, ct);
        string state = DemoState(order, attempt);
        if (state != "Waiting")
            return new(attemptId, order.Code, attempt.Amount, state);
        var seats = JsonSerializer.Deserialize<PosSeatChoice[]>(attempt.SeatsJson) ?? [];
        await CompleteAsync(order, attempt.MemberId, seats, PointsForAmount(order, attempt.Amount, attempt.FreeTicketDiscount), null,
            DemoReference(attemptId), ct, useFreeTicket: attempt.MemberRewardId != null,
            rewardId: attempt.MemberRewardId, expectedTotal: attempt.Amount);
        await transaction.CommitAsync(ct);
        QueueMemberTicketEmail(order, attempt.MemberId);
        return new(attemptId, order.Code, attempt.Amount, "Paid");
    }

    private void QueueMemberTicketEmail(CheckoutOrder order, int? memberId)
    {
        if (order.ShowtimeId is not null && memberId is not null)
            ticketMail.TicketsIssued(order.Id);
    }

    public async Task<PosPaymentStatus> GetStatusAsync(int employeeId, int orderId, CancellationToken ct)
    {
        var order = await RequireOrderAsync(orderId, employeeId, ct);
        var state = await GetVnpayStateAsync(orderId, ct);
        if (state == "Review")
            return new("Review");
        if (order.Status == "Paid")
            return new("Paid", await ReadSaleAsync(order, ct));
        if (order.Status != "Draft")
            return new("Cancelled");

        bool held = order.ShowtimeId is null
            ? PosCounterSale.ExpiresAt(order.CreatedAtUtc) > DateTime.UtcNow
            : await db.ShowtimeSeats.AnyAsync(seat => seat.HeldByOrderId == orderId && seat.HoldUntilUtc > DateTime.UtcNow, ct);
        if (held)
            return new(state switch
            {
                "Failed" => "Failed",
                "Waiting" => "VnpayWaiting",
                _ => "Waiting"
            });

        // A concurrent checkout can clear the hold and commit after the first read.
        order = await RequireOrderAsync(orderId, employeeId, ct);
        return order.Status == "Paid" ? new("Paid", await ReadSaleAsync(order, ct)) :
            new(order.Status == "Draft" ? "Expired" : "Cancelled");
    }

    private async Task<IDbContextTransaction> LockOrderAsync(int orderId, CancellationToken ct)
    {
        var order = await RequireOrderAsync(orderId, null, ct);
        bool hasProducts = await db.OrderProducts.AnyAsync(line => line.OrderId == orderId, ct);
        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await PosShiftService.LockEmployeeAsync(db, order.EmployeeId, ct);
            if (hasProducts)
                await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
            if (order.ShowtimeId is int showtimeId)
                await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{showtimeId}", ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private async Task<CheckoutOrder> RequireOrderAsync(int orderId, int? employeeId, CancellationToken ct)
    {
        var order = await ReadOrderAsync(orderId, ct);
        if (order is null || (employeeId is int employee && employee != order.EmployeeId))
            throw new PosPaymentException("order_not_found", "Không tìm thấy đơn bán vé.");
        return order;
    }

    private async Task<CheckoutQuote> ValidateAsync(CheckoutOrder order, int? memberId,
        IReadOnlyList<PosSeatChoice> choices, long points, CancellationToken ct, bool useFreeTicket = false,
        int? rewardId = null, bool useVnpaySnapshot = false)
    {
        if (order.Status != "Draft")
            throw new PosPaymentException("draft_unavailable", "Đơn đã được xử lý hoặc đã hủy.");

        var stockChannel = useVnpaySnapshot ? SaleChannel.Any : SaleChannel.Pos;
        if (order.ShowtimeId is not int showtimeId)
            return await ValidateCounterSaleAsync(order, memberId, choices, points, useFreeTicket, stockChannel, ct);

        var now = DateTime.UtcNow;
        if (order.StartsAtUtc is not { } startsAtUtc || startsAtUtc <= now ||
            (useVnpaySnapshot ? order.ShowtimeSalesStatus == ManagerShowtimeStatus.Cancelled : !order.IsOnSale))
            throw new PosPaymentException("showtime_closed", "Suất chiếu không còn mở bán.");
        await RequireOpenShiftAsync(order, ct);
        var member = await LockMemberAsync(memberId, ct);

        var seats = await db.ShowtimeSeats.Include(seat => seat.Seat)
            .Where(seat => seat.ShowtimeId == showtimeId && seat.HeldByOrderId == order.Id)
            .OrderBy(seat => seat.SeatId).ToListAsync(ct);
        if (seats.Count == 0 || seats.Any(seat => seat.HoldUntilUtc is null || seat.HoldUntilUtc <= now))
            throw new PosPaymentException("hold_expired", "Đã hết thời gian giữ ghế.");
        if (choices is null || choices.Count != seats.Count || choices.Any(choice => choice is null) ||
            !seats.Select(seat => seat.SeatId).SequenceEqual(choices.Select(choice => choice.SeatId).Order()))
            throw new PosPaymentException("invalid_selection", "Danh sách ghế không khớp lượt giữ.");

        var seatIds = seats.Select(seat => seat.SeatId).ToArray();
        if (seats.Any(seat => seat.IsBlocked || !seat.Seat.IsActive) ||
            await db.Tickets.AnyAsync(ticket => ticket.ShowtimeId == showtimeId && ticket.CancelledAtUtc == null &&
                seatIds.Contains(ticket.SeatId), ct))
            throw new PosPaymentException("seats_unavailable", "Một hoặc nhiều ghế không còn khả dụng.");

        var expected = choices.OrderBy(choice => choice.SeatId).ToArray();
        if (!useVnpaySnapshot)
        {
            var prices = await PosTicketPricing.GetAsync(db, showtimeId, order.Format!, startsAtUtc, ct);
            if (seats.Zip(expected).Any(pair => !prices.TryGetValue(pair.First.SeatType, out decimal price) ||
                    new PosSeatChoice(pair.First.SeatId, price) != pair.Second))
                throw new PosPaymentException("price_changed", "Giá vé đã thay đổi. Hãy tạo lại đơn.");
        }

        var products = await RequireProductsAsync(order.Id, now, stockChannel, ct);
        decimal ticketTotal = expected.Sum(seat => seat.ExpectedPrice);
        if (ticketTotal + products.Sum(line => line.UnitPrice * line.Quantity) != order.Subtotal)
            throw new PosPaymentException("price_changed", "Giá vé đã thay đổi. Hãy tạo lại đơn.");

        int? freeSeatId = null;
        int? freeRewardId = null;
        decimal freeDiscount = 0;
        if (useFreeTicket)
        {
            if (member is null || order.Format != "2D")
                throw new PosPaymentException("reward_unavailable", "Cần chọn hội viên có quyền vé miễn phí và suất 2D.");
            var reservedRewards = LoyaltyReservations.ReservedRewards(db, member.MemberId, order.Id, now);
            freeRewardId = await db.MemberRewards.AsNoTracking()
                .Where(reward => reward.MemberId == member.MemberId && reward.Status == "Available" &&
                    (rewardId == null || reward.MemberRewardId == rewardId) &&
                    (reward.ExpiresAtUtc == null || reward.ExpiresAtUtc > now) && !reservedRewards.Contains(reward.MemberRewardId))
                .OrderBy(reward => reward.ExpiresAtUtc == null).ThenBy(reward => reward.ExpiresAtUtc)
                .ThenBy(reward => reward.MemberRewardId).Select(reward => (int?)reward.MemberRewardId).FirstOrDefaultAsync(ct);
            if (freeRewardId is null)
                throw new PosPaymentException("reward_unavailable", "Quyền vé miễn phí đã hết hạn hoặc đã được sử dụng.");
            var freeSeat = expected.OrderByDescending(seat => seat.ExpectedPrice).First();
            freeSeatId = freeSeat.SeatId;
            freeDiscount = freeSeat.ExpectedPrice;
        }
        decimal discount = await ValidateDiscountAsync(order, member, points, ticketTotal - freeDiscount, ct);
        return new(seats, expected.ToDictionary(choice => choice.SeatId, choice => choice.ExpectedPrice),
            products, seats.Min(seat => seat.HoldUntilUtc!.Value), member,
            ticketTotal, discount + freeDiscount, freeRewardId, freeSeatId, freeDiscount);
    }

    /// <summary>Đơn chỉ bắp nước: không có ghế, và điểm hay vé miễn phí chỉ áp dụng cho tiền vé.</summary>
    private async Task<CheckoutQuote> ValidateCounterSaleAsync(CheckoutOrder order, int? memberId,
        IReadOnlyList<PosSeatChoice> choices, long points, bool useFreeTicket, SaleChannel stockChannel, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        DateTime expires = PosCounterSale.ExpiresAt(order.CreatedAtUtc);
        await RequireOpenShiftAsync(order, ct);
        if (expires <= now)
            throw new PosPaymentException("hold_expired", "Đã hết thời gian giữ món.");
        if (choices is { Count: > 0 })
            throw new PosPaymentException("invalid_selection", "Đơn chỉ bán bắp nước nên không có ghế.");
        if (points != 0 || useFreeTicket)
            throw new PosPaymentException("invalid_points", "Điểm và vé miễn phí chỉ áp dụng cho tiền vé.");
        var member = await LockMemberAsync(memberId, ct);
        var products = await RequireProductsAsync(order.Id, now, stockChannel, ct);
        if (products.Count == 0 || products.Sum(line => line.UnitPrice * line.Quantity) != order.Subtotal)
            throw new PosPaymentException("price_changed", "Giá món đã thay đổi. Hãy tạo lại đơn.");
        return new([], [], products, expires, member, 0, 0, null, null, 0);
    }

    private async Task RequireOpenShiftAsync(CheckoutOrder order, CancellationToken ct)
    {
        if (!await db.Shifts.AnyAsync(shift => shift.ShiftId == order.ShiftId &&
                shift.EmployeeUserId == order.EmployeeId && shift.Status == "Open", ct))
            throw new PosPaymentException("no_open_shift", "Ca bán của đơn không còn mở.");
    }

    private async Task<List<OrderProduct>> RequireProductsAsync(int orderId, DateTime now, SaleChannel stockChannel, CancellationToken ct)
    {
        var products = await db.OrderProducts.AsNoTracking().Where(line => line.OrderId == orderId).ToListAsync(ct);
        if (products.Count > 0)
        {
            int[] ids = products.Select(line => line.ProductId).ToArray();
            var stock = await concessions.Catalog(now, stockChannel, ids).ToDictionaryAsync(item => item.ProductId, ct);
            if (products.Any(line => !stock.TryGetValue(line.ProductId, out var item) || item.AvailableQuantity < 0))
                throw new PosPaymentException("product_unavailable", "Bắp nước không còn đủ. Hãy kiểm tra lại giỏ hàng.");
        }
        return products;
    }

    private async Task CompleteAsync(CheckoutOrder order, int? memberId, IReadOnlyList<PosSeatChoice> choices,
        long points, decimal? cash, string? bankReference, CancellationToken ct, string bankMethod = "VietQR",
        bool useFreeTicket = false, int? rewardId = null, decimal? expectedTotal = null, bool useVnpaySnapshot = false)
    {
        var quote = await ValidateAsync(order, memberId, choices, points, ct, useFreeTicket, rewardId, useVnpaySnapshot);
        var now = DateTime.UtcNow;
        if (quote.ExpiresAtUtc <= now)
            throw new PosPaymentException("hold_expired", "Đã hết thời gian giữ đơn.");

        decimal total = order.Subtotal - quote.Discount;
        if (expectedTotal is decimal expected && expected != total)
            throw new PosPaymentException("price_changed", "Báo giá đã thay đổi. Cần kiểm tra giao dịch.");
        if (cash is decimal received && (received < total || (total == 0 && received != 0)))
            throw new PosPaymentException("invalid_cash", "Số tiền khách đưa không hợp lệ hoặc chưa đủ.");
        string? method = total == 0 ? null : bankReference is null ? "Cash" : bankMethod;
        // EF models Orders.MemberId as required through an alternate key. SQL supports walk-ins.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.Orders
            SET Status = 'Paid', MemberId = {memberId}, PaidAtUtc = {now}, RewardDiscount = {quote.Discount},
                PaymentMethod = {method}, CashReceived = {(method == "Cash" ? cash : null)},
                BankReference = {bankReference}
            WHERE OrderId = {order.Id};
            """, ct);

        decimal remainingDiscount = quote.Discount - quote.FreeTicketDiscount;
        foreach (var seat in quote.Seats)
        {
            decimal price = quote.SeatPrices[seat.SeatId];
            bool isReward = seat.SeatId == quote.FreeSeatId;
            decimal ticketDiscount = isReward ? 0 : Math.Min(price, remainingDiscount);
            remainingDiscount -= ticketDiscount;
            db.Tickets.Add(new Ticket
            {
                OrderId = order.Id,
                ShowtimeId = seat.ShowtimeId,
                SeatId = seat.SeatId,
                MemberId = memberId,
                SeatCodeAtSale = seat.Seat.SeatCode,
                SeatTypeAtSale = seat.SeatType,
                FacePrice = price,
                PosPointDiscount = ticketDiscount,
                MemberRewardId = isReward ? quote.MemberRewardId : null,
                TicketCode = $"VE-{Guid.NewGuid():N}",
                IssuedAtUtc = now
            });
            seat.HeldByOrderId = null;
            seat.HoldUntilUtc = null;
        }

        db.StockMovements.AddRange(quote.Products.Select(line => new StockMovement
        {
            ProductId = line.ProductId,
            OrderProductId = line.OrderProductId,
            MovementType = "Sale",
            QuantityDelta = -line.Quantity,
            CreatedByUserId = order.EmployeeId,
            CreatedAtUtc = now
        }));
        var earned = PosMemberPolicy.Earn(quote.TicketTotal - quote.Discount, quote.Member?.TierCode ?? "Silver");
        RecordPoints(order, quote, points, earned.Tier, earned.Spendable);
        await db.SaveChangesAsync(ct);
        await PromoteMemberAsync(quote.Member, earned.Tier, ct);
    }

    private async Task<bool> MatchesCashRetryAsync(CheckoutOrder order, PosCashPayment payment, CancellationToken ct)
    {
        var freeTicket = await db.Tickets.Where(t => t.OrderId == order.Id && t.MemberRewardId != null)
            .Select(t => (decimal?)t.FacePrice).FirstOrDefaultAsync(ct);
        return payment.UseFreeTicket == freeTicket.HasValue &&
            order.Subtotal - order.Total == PosMemberPolicy.GetDiscount(payment.PointsToRedeem) + (freeTicket ?? 0);
    }

    private async Task<PosPaidSale> ReadSaleAsync(CheckoutOrder order, CancellationToken ct)
    {
        var tickets = await db.Tickets.AsNoTracking().Where(ticket => ticket.OrderId == order.Id)
            .OrderBy(ticket => ticket.SeatId)
            .Select(ticket => new PosIssuedTicket(ticket.SeatId, ticket.TicketCode, ticket.QrToken,
                ticket.FacePrice, ticket.RewardDiscount ?? 0))
            .ToArrayAsync(ct);
        return new(order.Code, order.Method, UtcOffset(order.PaidAtUtc!.Value),
            order.Total, order.CashReceived, order.BankReference, tickets);
    }

    private static DateTimeOffset UtcOffset(DateTime value) => new(value, TimeSpan.Zero);

    private Task<bool> HasDemoSchemaAsync(CancellationToken ct) => HasDemoSchemaAsync(db, ct);

    internal static Task<bool> HasDemoSchemaAsync(CinemaDbContext db, CancellationToken ct) =>
        db.Database.SqlQueryRaw<int>(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.PosDemoPayments', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .AnyAsync(value => value == 1, ct);

    private static string DemoReference(Guid id) => $"DEMO-{id:N}";

    private static string DemoState(CheckoutOrder order, PosDemoPayment attempt)
    {
        if (order.Status == "Paid" && order.BankReference == DemoReference(attempt.AttemptId))
            return "Paid";
        if (attempt.Cancelled || order.Status != "Draft")
            return "Cancelled";
        return attempt.ExpiresAtUtc <= DateTime.UtcNow ? "Expired" : "Waiting";
    }

    private sealed record CheckoutOrder(int Id, string Code, int EmployeeId, int? ShiftId, DateTime CreatedAtUtc,
        int? ShowtimeId, string? Format, DateTime? StartsAtUtc, string? ShowtimeSalesStatus, bool IsOnSale, string Status, decimal Total, decimal Subtotal,
        int? MemberId, string? Method, DateTime? PaidAtUtc, decimal? CashReceived, string? BankReference);

    private sealed record CheckoutQuote(List<ShowtimeSeat> Seats, Dictionary<int, decimal> SeatPrices,
        List<OrderProduct> Products, DateTime ExpiresAtUtc, Member? Member, decimal TicketTotal, decimal Discount, int? MemberRewardId, int? FreeSeatId,
        decimal FreeTicketDiscount);
}

public sealed record PosDemoCheckout(Guid AttemptId, string OrderCode, decimal Amount, string State, string? Message = null);

public sealed class PosPaymentException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
