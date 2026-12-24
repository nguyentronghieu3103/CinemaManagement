using System.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed partial class PosSeatHoldService
{
    /// <summary>Tạo đơn chỉ bán bắp nước. Món được giữ trong lúc thanh toán, không cần suất chiếu và ghế.</summary>
    public async Task<PosHoldResult> HoldProductsAsync(int employeeId, Guid draftKey, PosSeatHoldRequest request,
        CancellationToken ct)
    {
        var products = request.Concessions ?? [];
        if (draftKey == Guid.Empty || request.Seats is { Count: > 0 } || products.Count == 0 || !AreValid(products))
            return new(PosHoldFailure.InvalidSelection);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await PosShiftService.LockEmployeeAsync(db, employeeId, ct);
        await LockResourceAsync("Cinema.Pos.Concessions", ct);

        DateTime now = DateTime.UtcNow;
        // Hạn giữ tính từ lúc tạo đơn; cột thời gian chỉ lưu đến giây.
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        int? shiftId = await db.Shifts.Where(shift => shift.EmployeeUserId == employeeId && shift.Status == "Open")
            .Select(shift => (int?)shift.ShiftId).SingleOrDefaultAsync(ct);
        if (shiftId is null)
            return new(PosHoldFailure.NoOpenShift);

        string orderCode = CounterOrderCode(draftKey);
        var existing = await db.Orders.Where(order => order.OrderCode == orderCode)
            .Select(order => new { order.OrderId, order.CreatedByUserId, order.ShiftId, order.Status, order.CreatedAtUtc })
            .SingleOrDefaultAsync(ct);
        if (existing is not null)
        {
            // Gửi lại cùng một yêu cầu thì nhận lại đơn cũ, không gia hạn.
            if (existing.CreatedByUserId != employeeId || existing.ShiftId != shiftId || existing.Status != "Draft")
                return new(PosHoldFailure.DraftUnavailable);
            if (PosCounterSale.ExpiresAt(existing.CreatedAtUtc) <= now)
                return new(PosHoldFailure.HoldExpired);
            var saved = await ReadLinesAsync(existing.OrderId, ct);
            return SameCart(saved, products)
                ? Held(existing.OrderId, orderCode, existing.CreatedAtUtc, saved)
                : new(PosHoldFailure.DraftUnavailable);
        }

        if (request.PreviousDraftKey is Guid previousKey)
        {
            string previousCode = CounterOrderCode(previousKey);
            var previous = db.Orders.Where(order => order.OrderCode == previousCode && order.CreatedByUserId == employeeId &&
                order.ShiftId == shiftId && order.Status == "Draft");
            int? previousId = await previous.Select(order => (int?)order.OrderId).SingleOrDefaultAsync(ct);
            if (previousId is null || await HasActivePaymentAsync(previousId.Value, now, ct))
                return new(PosHoldFailure.DraftUnavailable);
            // Có lỗi ở bước sau thì giao dịch được hoàn tác và giỏ cũ vẫn còn.
            await previous.ExecuteUpdateAsync(set => set.SetProperty(order => order.Status, "Cancelled"), ct);
        }

        var (failure, lines) = await QuoteProductsAsync(products, now, ct);
        if (failure != PosHoldFailure.None)
            return new(failure);
        if (AddUp(0, lines) is not decimal subtotal)
            return new(PosHoldFailure.InvalidSelection);

        // EF coi ShowtimeId và MemberId là bắt buộc; SQL cho phép để trống với đơn tại quầy.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.Orders (OrderCode, CreatedByUserId, ShiftId, SalesChannel, Status, Subtotal, CreatedAtUtc)
            VALUES ({orderCode}, {employeeId}, {shiftId.Value}, 'POS', 'Draft', {subtotal}, {now});
            """, ct);
        int orderId = await db.Orders.Where(order => order.OrderCode == orderCode).Select(order => order.OrderId).SingleAsync(ct);
        AddLines(orderId, lines);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Held(orderId, orderCode, now, lines);
    }

    /// <summary>Hủy đơn chỉ bán bắp nước chưa thanh toán. Trả về false khi đơn đã thanh toán.</summary>
    public async Task<bool> ReleaseProductsAsync(int employeeId, Guid draftKey, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await PosShiftService.LockEmployeeAsync(db, employeeId, ct);
        string orderCode = CounterOrderCode(draftKey);
        var owned = db.Orders.Where(order => order.OrderCode == orderCode && order.CreatedByUserId == employeeId);
        var draft = await owned.Select(order => new { order.OrderId, order.Status }).SingleOrDefaultAsync(ct);
        if (draft?.Status != "Draft")
            return draft?.Status != "Paid";
        if (await IsAwaitingVnpayAsync(draft.OrderId, ct))
            throw new PosPaymentException("vnpay_pending", "Đơn đang chờ kết quả VNPAY. Chưa thể hủy đơn.");
        await owned.ExecuteUpdateAsync(set => set.SetProperty(order => order.Status, "Cancelled"), ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private static PosHoldResult Held(int orderId, string orderCode, DateTime createdAtUtc, IReadOnlyList<PosConcessionLine> lines) =>
        new(PosHoldFailure.None, new PosSeatHold(orderId, orderCode,
            new DateTimeOffset(PosCounterSale.ExpiresAt(createdAtUtc), TimeSpan.Zero), [], 0, lines));

    private static bool AreValid(IReadOnlyList<PosConcessionChoice> products) =>
        products.All(item => item is { ProductId: > 0, Quantity: > 0, ExpectedPrice: >= 0 }) &&
        products.Select(item => item.ProductId).Distinct().Count() == products.Count;

    private static bool SameCart(IEnumerable<PosConcessionLine> lines, IEnumerable<PosConcessionChoice> products) =>
        lines.Select(line => new PosConcessionChoice(line.ProductId, line.Quantity, line.UnitPrice))
            .SequenceEqual(products.OrderBy(product => product.ProductId));

    private Task<List<PosConcessionLine>> ReadLinesAsync(int orderId, CancellationToken ct) =>
        db.OrderProducts.Where(line => line.OrderId == orderId).OrderBy(line => line.ProductId)
            .Select(line => new PosConcessionLine(line.ProductId, line.ProductNameAtSale, line.Quantity, line.UnitPrice)).ToListAsync(ct);

    private void AddLines(int orderId, IEnumerable<PosConcessionLine> lines) =>
        db.OrderProducts.AddRange(lines.Select(line => new OrderProduct
        {
            OrderId = orderId, ProductId = line.ProductId, ProductNameAtSale = line.Name,
            Quantity = line.Quantity, UnitPrice = line.UnitPrice
        }));

    private async Task<(PosHoldFailure Failure, IReadOnlyList<PosConcessionLine> Lines)> QuoteProductsAsync(
        IReadOnlyList<PosConcessionChoice> products, DateTime now, CancellationToken ct)
    {
        var ids = products.Select(product => product.ProductId).ToArray();
        var catalog = (await concessions.Catalog(now, SaleChannel.Pos, ids).ToListAsync(ct)).ToDictionary(product => product.ProductId);
        if (products.Any(choice => !catalog.TryGetValue(choice.ProductId, out var item) || choice.Quantity > item.AvailableQuantity))
            return (PosHoldFailure.ProductUnavailable, []);
        if (products.Any(choice => catalog[choice.ProductId].Price != choice.ExpectedPrice))
            return (PosHoldFailure.ProductPriceChanged, []);
        return (PosHoldFailure.None, products.OrderBy(choice => choice.ProductId).Select(choice => new PosConcessionLine(
            choice.ProductId, catalog[choice.ProductId].Name, choice.Quantity, catalog[choice.ProductId].Price)).ToArray());
    }

    /// <summary>Tổng tiền đơn, hoặc null khi vượt mức cột tiền lưu được.</summary>
    private static decimal? AddUp(decimal ticketSubtotal, IEnumerable<PosConcessionLine> lines)
    {
        const decimal maxOrderAmount = 9999999999999999999m;
        decimal subtotal = ticketSubtotal;
        foreach (var line in lines)
        {
            decimal amount = line.UnitPrice * line.Quantity;
            if (amount > maxOrderAmount - subtotal)
                return null;
            subtotal += amount;
        }
        return subtotal > maxOrderAmount ? null : subtotal;
    }

    private async Task<bool> HasActivePaymentAsync(int orderId, DateTime now, CancellationToken ct) =>
        await PosCheckoutService.HasVnpaySchemaAsync(db, ct) &&
            await db.PosVnpayPayments.AnyAsync(a => a.OrderId == orderId && a.State != "Failed", ct) &&
            !await PosCheckoutService.IsQrCancelledAsync(db, orderId, ct) ||
        await PosCheckoutService.HasDemoSchemaAsync(db, ct) &&
            await db.PosDemoPayments.AnyAsync(a => a.OrderId == orderId && !a.Cancelled && a.ExpiresAtUtc > now, ct);

    private async Task<bool> IsAwaitingVnpayAsync(int orderId, CancellationToken ct) =>
        await PosCheckoutService.HasVnpaySchemaAsync(db, ct) &&
        await db.PosVnpayPayments.AnyAsync(payment => payment.OrderId == orderId &&
            payment.State == "Waiting" && payment.ExpiresAtUtc > DateTime.UtcNow, ct);

    private static string CounterOrderCode(Guid draftKey) => $"BN-{draftKey:N}";
}
