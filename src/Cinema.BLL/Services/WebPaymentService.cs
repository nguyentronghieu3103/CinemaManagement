using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class WebPaymentService(CinemaDbContext db, CustomerBookingService booking, CustomerTicketLookupService tickets)
{
    public async Task<CustomerWebPaymentStatus?> StatusAsync(Guid attemptId, int userId, CancellationToken ct)
    {
        var data = await (from payment in db.WebVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.AttemptId == attemptId && (order.CreatedByUserId == userId || order.Member.UserAccountId == userId)
            select new { payment.State, payment.ExpiresAtUtc, order.OrderCode }).SingleOrDefaultAsync(ct);
        if (data is null)
            return null;

        string state = data.State == "Waiting" && data.ExpiresAtUtc <= DateTime.UtcNow ? "Expired" : data.State;
        return new(state, state == "Paid" ? data.OrderCode : null);
    }

    /// <summary>Các đơn khách đã sang VNPAY nhưng chưa trả, còn trong giờ giữ.</summary>
    public async Task<CustomerPendingPayment[]> PendingAsync(int userId, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var rows = await (from payment in OwnPayments(userId).AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.State == "Waiting" && payment.ExpiresAtUtc > now
            orderby payment.ExpiresAtUtc
            select new
            {
                payment.AttemptId, payment.OrderId, payment.Purpose, payment.Amount, payment.ExpiresAtUtc, order.OrderCode,
                order.Showtime.ShowtimeId, order.Showtime.StartsAtUtc, Movie = order.Showtime.Movie.Title,
                Room = order.Showtime.Auditorium.AuditoriumName,
                Seats = db.ShowtimeSeats.Where(seat => seat.HeldByOrderId == order.OrderId)
                    .OrderBy(seat => seat.Seat.RowNumber).ThenBy(seat => seat.Seat.ColumnNumber)
                    .Select(seat => seat.Seat.SeatCode).ToList(),
                Products = db.WebStockReservations.Where(line => line.AttemptId == payment.AttemptId)
                    .Join(db.Products, line => line.ProductId, product => product.ProductId,
                        (line, product) => new CustomerTicketComboDto(product.ProductName, line.Quantity, 0)).ToList()
            }).ToListAsync(ct);
        var payable = (await Payable(OwnPayments(userId), now).Select(payment => payment.AttemptId).ToListAsync(ct)).ToHashSet();
        return rows.Select(row => new CustomerPendingPayment(row.AttemptId, row.OrderId, row.ShowtimeId, row.Purpose == "AddOn",
            row.OrderCode, row.Movie, row.Room, new DateTimeOffset(row.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).ToString("HH:mm dd/MM/yyyy"),
            row.Seats, row.Products, row.Amount, Math.Max(1, (int)(row.ExpiresAtUtc - now).TotalSeconds),
            payable.Contains(row.AttemptId))).ToArray();
    }

    /// <summary>Lấy lại đúng lượt trả cũ. Trả về null nếu không còn trả được.</summary>
    public async Task<PosVnpayCheckout?> ResumeAsync(Guid attemptId, int userId, CancellationToken ct)
    {
        var data = await (from payment in Payable(OwnPayments(userId), DateTime.UtcNow).AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.AttemptId == attemptId
            select new { Payment = payment, order.OrderCode }).SingleOrDefaultAsync(ct);
        return data is null ? null : Checkout(data.Payment, data.OrderCode);
    }

    /// <summary>
    /// Khách hủy đơn đang chờ trả: trả ghế và bắp nước ngay. Cùng cách đóng lượt VNPAY với nút "Hủy mã QR" tại quầy.
    /// </summary>
    public async Task<bool> CancelAsync(Guid attemptId, int userId, CancellationToken ct)
    {
        var info = await (from payment in OwnPayments(userId).AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.AttemptId == attemptId
            select new { payment.OrderId, payment.Purpose, order.OrderCode, order.ShowtimeId }).SingleOrDefaultAsync(ct);
        if (info is null)
            return false;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        bool isBooking = info.Purpose == "Booking";
        if (isBooking)
            await LockBookingAsync(info.OrderId, info.ShowtimeId, ct);
        else
            await PosOrderService.LockRefundAsync(db, info.OrderId, ct);
        var now = DateTime.UtcNow;
        var attempt = await db.WebVnpayPayments.SingleAsync(payment => payment.AttemptId == attemptId, ct);
        if (attempt.State != "Waiting" || attempt.ExpiresAtUtc <= now)
            return false;

        db.AuditLogs.Add(VnpayAttempts.Cancel(attempt, info.OrderCode, userId, "WebPaymentCancelled", now));
        await db.SaveChangesAsync(ct);
        if (isBooking)
            await ReleaseBookingAsync(info.OrderId, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private IQueryable<WebVnpayPayment> OwnPayments(int userId) => db.WebVnpayPayments.Where(payment =>
        db.Orders.Any(order => order.OrderId == payment.OrderId &&
            (order.CreatedByUserId == userId || order.Member.UserAccountId == userId)));

    // Suất đã hủy, hoặc vé đã vào rạp hay đang hoàn, thì trả tiếp cũng không nhận được hàng.
    private IQueryable<WebVnpayPayment> Payable(IQueryable<WebVnpayPayment> payments, DateTime now) => payments.Where(payment =>
        payment.State == "Waiting" && payment.ExpiresAtUtc > now &&
        db.Orders.Any(order => order.OrderId == payment.OrderId && order.Showtime.SalesStatus != "Cancelled" &&
            (payment.Purpose == "Booking" ? order.Status == "PendingPayment" : order.Status == "Paid" &&
                !db.Tickets.Any(ticket => ticket.OrderId == order.OrderId && ticket.CheckedInAtUtc != null) &&
                !order.RefundRequests.Any(refund => refund.Status == "Pending" || refund.Status == "Approved" || refund.Status == "Refunded"))));

    private async Task LockBookingAsync(int orderId, int? showtimeId, CancellationToken ct)
    {
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Web.Checkout:{orderId}", ct);
        if (showtimeId is int show)
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{show}", ct);
    }

    private async Task ReleaseBookingAsync(int orderId, CancellationToken ct)
    {
        await db.ShowtimeSeats.Where(s => s.HeldByOrderId == orderId).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.HeldByOrderId, (int?)null)
            .SetProperty(s => s.HoldUntilUtc, (DateTime?)null), ct);
        await db.Orders.Where(o => o.OrderId == orderId && o.Status == "PendingPayment")
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, "Cancelled"), ct);
    }

    public async Task<bool> IsWebAttemptAsync(Guid attemptId, CancellationToken ct) =>
        await HasSchemaAsync(ct) && await db.WebVnpayPayments.AnyAsync(p => p.AttemptId == attemptId, ct);

    public async Task<string?> ApplyNotificationAsync(PosVnpayNotification notification, CancellationToken ct)
    {
        if (!await HasSchemaAsync(ct))
            return null;
        var data = await (from payment in db.WebVnpayPayments.AsNoTracking()
            join order in db.Orders.AsNoTracking() on payment.OrderId equals order.OrderId
            where payment.AttemptId == notification.AttemptId
            select new { Payment = payment, order.ShowtimeId, Actor = order.Member.UserAccountId ?? order.CreatedByUserId })
            .SingleOrDefaultAsync(ct);
        if (data is null)
            return null;

        var attempt = data.Payment;
        if (attempt.Amount * 100 != notification.AmountInMinorUnits)
            return "04";
        if (attempt.State is "Paid" or "Review" or "Resolved")
            return "02";
        if (notification.Outcome == PosVnpayOutcome.Pending)
            return "99";

        if (notification.Outcome == PosVnpayOutcome.Paid && attempt.State == "Waiting" && attempt.ExpiresAtUtc > DateTime.UtcNow)
        {
            bool completed = attempt.Purpose == "Booking"
                ? (await booking.CompletePaymentAsync(data.Actor,
                    JsonSerializer.Deserialize<CustomerConfirmBookingRequest>(attempt.RequestJson)!, notification, ct)).Ok
                : (await tickets.CompleteAddOnAsync(
                    JsonSerializer.Deserialize<CustomerAddComboRequest>(attempt.RequestJson)!, data.Actor, notification, ct)).Ok;
            if (completed)
                return "00";
            db.ChangeTracker.Clear();
        }

        string state = notification.Outcome == PosVnpayOutcome.Failed ? "Failed" : "Review";
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (attempt.Purpose == "Booking")
            await LockBookingAsync(attempt.OrderId, data.ShowtimeId, ct);
        int changed = await db.WebVnpayPayments.Where(p => p.AttemptId == attempt.AttemptId &&
                (p.State == "Waiting" || (state == "Review" && p.State == "Failed")))
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.State, state)
                .SetProperty(p => p.GatewayReference, notification.TransactionNo), ct);
        if (changed == 1 && state == "Failed" && attempt.Purpose == "Booking")
            await ReleaseBookingAsync(attempt.OrderId, ct);
        await transaction.CommitAsync(ct);
        return changed == 1 ? "00" : "02";
    }

    internal static WebVnpayPayment NewAttempt(int orderId, string purpose, decimal amount, DateTime expiresAt,
        string request, string quote, DateTime now) => new()
    {
        AttemptId = Guid.NewGuid(), OrderId = orderId, Purpose = purpose, Amount = amount,
        CreatedAtUtc = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)),
        // CSDL chỉ lưu tới giây. Bỏ phần lẻ để lần "Trả tiếp" ra đúng link cũ.
        ExpiresAtUtc = expiresAt.AddTicks(-(expiresAt.Ticks % TimeSpan.TicksPerSecond)),
        RequestJson = request, QuoteJson = quote
    };

    internal static void Reserve(CinemaDbContext db, WebVnpayPayment payment, IEnumerable<OrderProduct> lines)
    {
        db.WebVnpayPayments.Add(payment);
        db.WebStockReservations.AddRange(lines.Select(line => new WebStockReservation
        {
            Payment = payment, ProductId = line.ProductId, Quantity = line.Quantity
        }));
    }

    internal static PosVnpayCheckout Checkout(WebVnpayPayment attempt, string orderCode) =>
        new(attempt.AttemptId, orderCode, attempt.Amount, new DateTimeOffset(attempt.CreatedAtUtc, TimeSpan.Zero),
            new DateTimeOffset(attempt.ExpiresAtUtc, TimeSpan.Zero));

    private Task<bool> HasSchemaAsync(CancellationToken ct) => db.Database.SqlQueryRaw<int>(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.WebVnpayPayments', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
        .AnyAsync(value => value == 1, ct);
}

public sealed record CustomerPendingPayment(Guid AttemptId, int OrderId, int ShowtimeId, bool IsAddOn, string OrderCode,
    string Movie, string Room, string Time, IReadOnlyList<string> Seats, IReadOnlyList<CustomerTicketComboDto> Products,
    decimal Amount, int SecondsLeft, bool CanResume);

public sealed record CustomerWebPaymentStatus(string State, string? OrderCode);
