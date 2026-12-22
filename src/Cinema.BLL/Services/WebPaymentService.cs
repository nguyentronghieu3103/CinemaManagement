using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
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
        if (attempt.Purpose == "Booking" && data.ShowtimeId is int showtimeId)
        {
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Web.Checkout:{attempt.OrderId}", ct);
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{showtimeId}", ct);
        }
        int changed = await db.WebVnpayPayments.Where(p => p.AttemptId == attempt.AttemptId &&
                (p.State == "Waiting" || (state == "Review" && p.State == "Failed")))
            .ExecuteUpdateAsync(update => update.SetProperty(p => p.State, state)
                .SetProperty(p => p.GatewayReference, notification.TransactionNo), ct);
        if (changed == 1 && state == "Failed" && attempt.Purpose == "Booking")
        {
            await db.ShowtimeSeats.Where(s => s.HeldByOrderId == attempt.OrderId).ExecuteUpdateAsync(set => set
                .SetProperty(s => s.HeldByOrderId, (int?)null)
                .SetProperty(s => s.HoldUntilUtc, (DateTime?)null), ct);
            await db.Orders.Where(o => o.OrderId == attempt.OrderId && o.Status == "PendingPayment")
                .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, "Cancelled"), ct);
        }
        await transaction.CommitAsync(ct);
        return changed == 1 ? "00" : "02";
    }

    internal static WebVnpayPayment NewAttempt(int orderId, string purpose, decimal amount, DateTime expiresAt,
        string request, string quote, DateTime now) => new()
    {
        AttemptId = Guid.NewGuid(), OrderId = orderId, Purpose = purpose, Amount = amount,
        CreatedAtUtc = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)), ExpiresAtUtc = expiresAt,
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

public sealed record CustomerWebPaymentStatus(string State, string? OrderCode);
