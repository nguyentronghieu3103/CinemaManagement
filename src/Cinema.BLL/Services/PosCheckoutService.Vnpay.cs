using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed partial class PosCheckoutService
{
    public async Task<PosVnpayCheckout> StartVnpayAsync(int employeeId, int orderId, PosQrPayment payment,
        CancellationToken ct)
    {
        if (!await HasVnpaySchemaAsync(ct))
            throw new PosPaymentException("vnpay_schema_missing", "Cần chạy script 09_Add_Pos_Vnpay_Sandbox.sql.");

        await using var transaction = await LockOrderAsync(orderId, ct);
        var order = await RequireOrderAsync(orderId, employeeId, ct);
        if (await HasDemoSchemaAsync(ct) && await db.PosDemoPayments.AnyAsync(item => item.OrderId == orderId &&
                !item.Cancelled && item.ExpiresAtUtc > DateTime.UtcNow, ct))
            throw new PosPaymentException("qr_pending", "Đơn đang có mã thanh toán thử. Vui lòng tạo đơn mới.");

        var quote = await ValidateAsync(order, payment.MemberId, payment.Seats, payment.PointsToRedeem, ct, payment.UseFreeTicket);
        decimal amount = order.Subtotal - quote.Discount;
        if (amount is < 5_000m or > 9_999_999_999m)
            throw new PosPaymentException("vnpay_amount", "Số tiền nằm ngoài mức hỗ trợ của VNPAY.");
        var attempt = await db.PosVnpayPayments.SingleOrDefaultAsync(item => item.OrderId == orderId, ct);
        var now = DateTime.UtcNow;
        if (quote.ExpiresAtUtc <= now)
            throw new PosPaymentException("hold_expired", "Đã hết thời gian giữ ghế.");

        string seats = JsonSerializer.Serialize(payment.Seats.OrderBy(seat => seat.SeatId));
        if (attempt is null)
        {
            attempt = new PosVnpayPayment
            {
                OrderId = orderId,
                AttemptId = Guid.NewGuid(),
                Amount = amount,
                MemberId = payment.MemberId,
                MemberRewardId = quote.MemberRewardId,
                FreeTicketDiscount = quote.FreeTicketDiscount,
                CreatedAtUtc = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)),
                ExpiresAtUtc = quote.ExpiresAtUtc,
                SeatsJson = seats
            };
            db.PosVnpayPayments.Add(attempt);
            await db.SaveChangesAsync(ct);
        }
        else if (attempt.State != "Waiting" || attempt.MemberId != payment.MemberId ||
            attempt.MemberRewardId != quote.MemberRewardId || attempt.Amount != amount || attempt.SeatsJson != seats || attempt.ExpiresAtUtc <= now)
        {
            throw new PosPaymentException("vnpay_existing_payment",
                "Lượt thanh toán VNPAY của đơn này không thể tạo lại. Kiểm tra trạng thái trước khi tiếp tục.");
        }

        await transaction.CommitAsync(ct);
        return new(attempt.AttemptId, order.Code, attempt.Amount, UtcOffset(attempt.CreatedAtUtc),
            UtcOffset(attempt.ExpiresAtUtc));
    }

    public async Task<string> ApplyVnpayNotificationAsync(PosVnpayNotification notification, CancellationToken ct)
    {
        if (!await HasVnpaySchemaAsync(ct))
            return "99";

        int? orderId = await db.PosVnpayPayments.Where(item => item.AttemptId == notification.AttemptId)
            .Select(item => (int?)item.OrderId).SingleOrDefaultAsync(ct);
        if (orderId is null)
            return "01";

        await using var transaction = await LockOrderAsync(orderId.Value, ct);
        var attempt = await db.PosVnpayPayments.SingleAsync(item => item.AttemptId == notification.AttemptId, ct);
        if (attempt.Amount * 100 != notification.AmountInMinorUnits)
            return "04";
        if (attempt.State is "Paid" or "Review" or "Resolved" ||
            (notification.Outcome == PosVnpayOutcome.Failed && attempt.State == "Failed"))
            return "02";

        if (notification.Outcome == PosVnpayOutcome.Pending)
            return "99";

        if (notification.Outcome == PosVnpayOutcome.Paid)
        {
            attempt.GatewayReference = notification.TransactionNo;
            var order = await RequireOrderAsync(orderId.Value, null, ct);
            string bankReference = $"VNPAY-SBX-{notification.TransactionNo}";
            if (attempt.ExpiresAtUtc <= DateTime.UtcNow ||
                await db.Orders.AnyAsync(item => item.BankReference == bankReference, ct))
            {
                attempt.State = "Review";
            }
            else
            {
                try
                {
                    var seats = JsonSerializer.Deserialize<PosSeatChoice[]>(attempt.SeatsJson) ?? [];
                    await CompleteAsync(order, attempt.MemberId, seats, PointsForAmount(order, attempt.Amount, attempt.FreeTicketDiscount), null,
                        bankReference, ct, bankMethod: "VNPAY", useFreeTicket: attempt.MemberRewardId != null,
                        rewardId: attempt.MemberRewardId, expectedTotal: attempt.Amount);
                    attempt.State = "Paid";
                }
                catch (PosPaymentException)
                {
                    // An acknowledged payment with no usable booking must remain available for reconciliation.
                    attempt.State = "Review";
                }
            }
        }
        else if (notification.Outcome == PosVnpayOutcome.Review)
        {
            attempt.GatewayReference = notification.TransactionNo;
            attempt.State = "Review";
        }
        else
        {
            attempt.State = "Failed";
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return "00";
    }

    private async Task<string?> GetVnpayStateAsync(int orderId, CancellationToken ct) =>
        await HasVnpaySchemaAsync(ct)
            ? await db.PosVnpayPayments.Where(item => item.OrderId == orderId).Select(item => item.State)
                .SingleOrDefaultAsync(ct)
            : null;

    private async Task EnsureNoVnpayPaymentAsync(int orderId, CancellationToken ct)
    {
        string? state = await GetVnpayStateAsync(orderId, ct);
        if (state is "Waiting" or "Review")
            throw new PosPaymentException("vnpay_pending",
                "Đơn đang chờ kết quả hoặc cần đối soát VNPAY. Chưa thể thu tiền mặt.");
    }

    private Task<bool> HasVnpaySchemaAsync(CancellationToken ct) =>
        HasVnpaySchemaAsync(db, ct);

    internal static Task<bool> HasVnpaySchemaAsync(CinemaDbContext database, CancellationToken ct) =>
        database.Database.SqlQueryRaw<int>(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.PosVnpayPayments', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .AnyAsync(value => value == 1, ct);
}

public sealed record PosVnpayCheckout(Guid AttemptId, string OrderCode, decimal Amount, DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record PosVnpayNotification(Guid AttemptId, long AmountInMinorUnits, string? TransactionNo,
    PosVnpayOutcome Outcome);

public enum PosVnpayOutcome
{
    Paid,
    Failed,
    Pending,
    Review
}
