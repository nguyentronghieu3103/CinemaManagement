using System.Data;
using System.Globalization;
using System.Text.Json;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class PosShiftService(CinemaDbContext db)
{
    private const string Open = "Open";
    private const string Closed = "Closed";
    private const string Reconciled = "Reconciled";
    private const string ShiftEntity = "Shift";
    private const string ClosedOnBehalf = "ShiftClosedOnBehalf";
    private static readonly HashSet<int> Denominations = [1000, 2000, 5000, 10000, 20000, 50000, 100000, 200000, 500000];

    public async Task<PosShiftOverview> OverviewAsync(int employeeId, CancellationToken ct)
    {
        var shifts = db.Shifts.AsNoTracking().Where(shift => shift.EmployeeUserId == employeeId);
        int? currentId = await shifts.Where(shift => shift.Status == Open).Select(shift => (int?)shift.ShiftId)
            .SingleOrDefaultAsync(ct);
        var history = await Rows(shifts.Where(shift => shift.Status != Open)
                .OrderByDescending(shift => shift.Status == Closed && shift.ReviewNote != null)
                .ThenByDescending(shift => shift.ClosedAtUtc).ThenByDescending(shift => shift.ShiftId).Take(4))
            .ToArrayAsync(ct);
        return new(currentId is int id ? await DetailAsync(id, employeeId, ct) : null, history);
    }

    public async Task<PosShiftDetail> OpenAsync(int employeeId, PosOpenShift input, CancellationToken ct)
    {
        string terminal = input.TerminalCode?.Trim().ToUpperInvariant() ?? "";
        string label = input.ShiftLabel?.Trim() ?? "";
        string? note = CleanNote(input.Note, 400);
        if (!PosShiftRules.IsValidTerminalCode(terminal))
            throw new PosPaymentException("invalid_shift", PosShiftRules.TerminalCodeError);
        if (label.Length is < 1 or > 50)
            throw new PosPaymentException("invalid_shift", "Tên ca không được trống và tối đa 50 ký tự.");
        if (!PosShiftRules.IsValidOpeningCash(input.OpeningCash))
            throw new PosPaymentException("invalid_shift", PosShiftRules.OpeningCashError);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.ShiftOptions", ct);
        var (scheduledStart, scheduledEnd) = await new ShiftOptionsService(db).ValidateOpeningAsync(terminal, label, ct);
        await LockEmployeeAsync(db, employeeId, ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.ShiftTerminal:{terminal}", ct);
        // Admin có thể vừa đổi vai trò hoặc khóa tài khoản này.
        if (!await db.UserAccounts.AnyAsync(user => user.UserAccountId == employeeId && user.IsActive && user.RoleCode == "Employee", ct))
            throw new PosPaymentException("shift_not_allowed", "Tài khoản này không còn được mở ca. Hãy đăng nhập lại.");
        if (await db.Shifts.AnyAsync(shift => shift.Status == Open && shift.EmployeeUserId == employeeId, ct))
            throw new PosPaymentException("shift_already_open", "Bạn đang có ca mở.");
        if (await db.Shifts.AnyAsync(shift => shift.Status == Open && shift.TerminalCode == terminal, ct))
            throw new PosPaymentException("terminal_in_use", "Quầy này đang có người mở ca.");

        DateTime now = DateTime.UtcNow;
        var shift = new Shift
        {
            ShiftCode = $"CA-{Guid.NewGuid().ToString("N")[..20].ToUpperInvariant()}",
            EmployeeUserId = employeeId,
            TerminalCode = terminal,
            ShiftLabel = label,
            ScheduledStartLocal = scheduledStart,
            ScheduledEndLocal = scheduledEnd,
            WorkDateLocal = DateOnly.FromDateTime(Utc(now).ToOffset(CinemaLocalTime.Offset).DateTime),
            OpenedAtUtc = now,
            OpeningCash = input.OpeningCash,
            OpeningNote = note,
            Status = Open
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync(ct);
        Log(employeeId, shift.ShiftId, "ShiftOpened", new { terminal, label, input.OpeningCash }, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await DetailAsync(shift.ShiftId, employeeId, ct);
    }

    /// <summary>Sửa quỹ đầu ca nhập nhầm. Đã thu hoặc chi tiền mặt thì chỉ còn ghi chú chênh lệch lúc bàn giao.</summary>
    public async Task<PosShiftDetail> UpdateOpeningCashAsync(int id, int employeeId, PosOpeningCash input, CancellationToken ct)
    {
        if (!PosShiftRules.IsValidOpeningCash(input.OpeningCash))
            throw new PosPaymentException("invalid_shift", PosShiftRules.OpeningCashError);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockEmployeeAsync(db, employeeId, ct);
        var shift = await db.Shifts.SingleOrDefaultAsync(item => item.ShiftId == id &&
            item.EmployeeUserId == employeeId, ct) ?? throw Missing();
        if (shift.Status != Open)
            throw new PosPaymentException("shift_not_editable", "Ca này đã được gửi bàn giao hoặc đã được đóng hộ. Hãy tải lại.");
        var totals = await TotalsAsync(id, ct);
        if (totals.Cash != 0 || totals.Refunded != 0)
            throw new PosPaymentException("opening_cash_locked",
                "Ca đã có giao dịch tiền mặt nên không sửa được quỹ đầu ca. Hãy ghi chú chênh lệch khi bàn giao.");

        if (shift.OpeningCash != input.OpeningCash)
        {
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = employeeId, EntityType = ShiftEntity, EntityKey = id.ToString(CultureInfo.InvariantCulture),
                ActionCode = "ShiftOpeningCashChanged", OccurredAtUtc = DateTime.UtcNow,
                DetailsJson = AuditDetails.Json(new
                {
                    shift.ShiftCode, terminal = shift.TerminalCode, label = shift.ShiftLabel,
                    changes = AuditDetails.Diff([("Tiền đầu ca", shift.OpeningCash)], [("Tiền đầu ca", input.OpeningCash)])
                })
            });
            shift.OpeningCash = input.OpeningCash;
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return await DetailAsync(id, employeeId, ct);
    }

    public async Task<PosShiftDetail> DetailAsync(int id, int? employeeId, CancellationToken ct)
    {
        long version = await VersionAsync(id, ct);
        var query = db.Shifts.AsNoTracking().Where(shift => shift.ShiftId == id &&
            (employeeId == null || shift.EmployeeUserId == employeeId));
        var row = await Rows(query).SingleOrDefaultAsync(ct) ?? throw Missing();
        var values = await query.Select(shift => new
        {
            shift.OpeningCash, shift.CashReceived, shift.CashRefunded, shift.CashCounted,
            shift.ClosingNote, shift.ReviewedAtUtc,
            ReviewedBy = shift.ReviewedByUserId == null ? null : shift.ReviewedByUser.DisplayName
        }).SingleAsync(ct);
        var totals = await TotalsAsync(id, ct);
        var counts = await db.ShiftCashCounts.AsNoTracking().Where(item => item.ShiftId == id)
            .OrderByDescending(item => item.Denomination)
            .Select(item => new PosShiftCount(item.Denomination, item.Quantity)).ToArrayAsync(ct);
        return new(row, values.OpeningCash, values.CashReceived ?? totals.Cash, values.CashRefunded ?? totals.Refunded,
            totals.Gross, totals.Bank, totals.Orders, totals.Tickets, totals.CancelledTickets, values.CashCounted,
            values.ClosingNote, values.ReviewedBy, values.ReviewedAtUtc == null ? null : Utc(values.ReviewedAtUtc.Value),
            counts, version);
    }

    public async Task<PosShiftDetail> HandoverAsync(int id, int employeeId, PosShiftHandover input, CancellationToken ct)
    {
        string? note = CleanNote(input.Note, 500);
        decimal counted = CountedCash(input.Counts);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockEmployeeAsync(db, employeeId, ct);
        var shift = await db.Shifts.SingleOrDefaultAsync(item => item.ShiftId == id &&
            item.EmployeeUserId == employeeId, ct) ?? throw Missing();
        bool recount = shift.Status == Closed && !string.IsNullOrWhiteSpace(shift.ReviewNote);
        if (shift.Status != Open && !recount)
            throw new PosPaymentException("shift_not_editable", "Ca này đã được gửi bàn giao hoặc đã được đóng hộ. Hãy tải lại.");

        DateTime now = DateTime.UtcNow;
        if (!recount)
            await StopSellingAsync(shift, "Ca còn đơn chưa thanh toán xong. Hoàn tất hoặc hủy đơn trước khi kết ca.", now, ct);

        decimal expected = shift.OpeningCash + shift.CashReceived!.Value - shift.CashRefunded!.Value;
        if (counted != expected && note is null)
            throw new PosPaymentException("closing_note_required", "Nhập lý do chênh lệch tiền mặt trước khi gửi bàn giao.");

        shift.Status = Closed;
        shift.CashCounted = counted;
        shift.ClosingNote = note;
        shift.ReviewNote = null;
        await ReplaceCountsAsync(id, input.Counts, ct);
        Log(employeeId, id, recount ? "ShiftResubmitted" : "ShiftClosed", new { expected, counted, note, input.Counts }, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await DetailAsync(id, employeeId, ct);
    }

    /// <summary>
    /// Quản lý hoặc Admin đếm tiền và đóng ca khi nhân viên quên bàn giao hoặc không quay lại kiểm đếm.
    /// Ca được đối soát xong luôn; lý do và chênh lệch lưu lại cho nhân viên và Admin xem.
    /// </summary>
    public async Task<PosShiftReviewDetail> CloseOnBehalfAsync(int id, int actor, PosShiftCloseOnBehalf input, CancellationToken ct)
    {
        string reason = CleanNote(input.Reason, 500) ??
            throw new PosPaymentException("review_note_required", "Nhập lý do đóng ca hộ.");
        decimal counted = CountedCash(input.Counts);
        int employeeId = await db.Shifts.Where(item => item.ShiftId == id)
            .Select(item => (int?)item.EmployeeUserId).SingleOrDefaultAsync(ct) ?? throw Missing();
        if (actor == employeeId)
            throw new PosPaymentException("own_shift_review", "Bạn không thể đóng hộ ca do mình mở.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockEmployeeAsync(db, employeeId, ct);
        var shift = await db.Shifts.SingleAsync(item => item.ShiftId == id, ct);
        bool wasOpen = shift.Status == Open;
        if (!wasOpen && (shift.Status != Closed || string.IsNullOrWhiteSpace(shift.ReviewNote)))
            throw new PosPaymentException("shift_review_changed", "Nhân viên vừa gửi bàn giao hoặc ca đã được đối soát. Hãy tải lại.");
        if (await VersionAsync(id, ct) != input.Version)
            throw new PosPaymentException("shift_review_changed", "Ca vừa thay đổi. Tải lại trước khi đóng hộ.");

        DateTime now = DateTime.UtcNow;
        if (wasOpen)
            await StopSellingAsync(shift, "Ca còn đơn đang chờ thanh toán. Chờ vài phút cho đơn hoàn tất hoặc hết hạn rồi thử lại.", now, ct);
        decimal expected = shift.OpeningCash + shift.CashReceived!.Value - shift.CashRefunded!.Value;
        if (expected != input.ExpectedCash)
            throw new PosPaymentException("shift_review_changed",
                "Ca vừa có thêm giao dịch tiền mặt trong lúc kiểm đếm. Tải lại và đếm lại quỹ.");

        var previous = new { shift.CashCounted, shift.ClosingNote, shift.ReviewNote };
        shift.Status = Reconciled;
        shift.CashCounted = counted;
        shift.ClosingNote ??= "Ca được đóng hộ.";
        shift.ReviewNote = reason;
        shift.ReviewedByUserId = actor;
        shift.ReviewedAtUtc = now;
        await ReplaceCountsAsync(id, input.Counts, ct);
        Log(actor, id, ClosedOnBehalf, new
        {
            shift.ShiftCode, wasOpen, expected, counted, difference = counted - expected, reason, input.Counts,
            previous = wasOpen ? null : previous
        }, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await ReviewDetailAsync(id, ct);
    }

    /// <summary>Việc cần làm trước: ca chờ duyệt, rồi ca đang mở hoặc chờ đếm lại (cũ nhất trước), rồi lịch sử.</summary>
    public Task<PosShiftRow[]> ReviewQueueAsync(CancellationToken ct) => Rows(db.Shifts.AsNoTracking()
        .OrderBy(shift => shift.Status == Reconciled ? 2 : shift.Status == Closed && shift.ReviewNote == null ? 0 : 1)
        .ThenBy(shift => shift.Status == Open ? shift.OpenedAtUtc : DateTime.MaxValue)
        .ThenByDescending(shift => shift.ClosedAtUtc).ThenByDescending(shift => shift.ShiftId).Take(100)).ToArrayAsync(ct);

    public async Task<PosShiftReviewDetail> ReviewDetailAsync(int id, CancellationToken ct)
    {
        var detail = await DetailAsync(id, null, ct);
        var sales = await PaidOrders(id).OrderByDescending(order => order.PaidAtUtc).ThenByDescending(order => order.OrderId)
            .Take(50).Select(order => new PosShiftMovement(Utc(order.PaidAtUtc!.Value),
                order.OrderCode, "Sale", order.PaymentMethod, order.TotalAmount ?? 0)).ToArrayAsync(ct);
        var refunds = await CashRefunds(id).OrderByDescending(item => item.ProcessedAtUtc)
            .ThenByDescending(item => item.RefundRequestId).Take(50)
            .Select(item => new PosShiftMovement(Utc(item.ProcessedAtUtc!.Value),
                item.Order.OrderCode, "Refund", item.RefundMethod, -(item.RefundAmount ?? 0))).ToArrayAsync(ct);
        return new(detail, sales.Concat(refunds).OrderByDescending(item => item.Time).Take(50).ToArray());
    }

    public async Task<PosShiftReviewDetail> ReviewAsync(int id, int actor, PosShiftReview input, CancellationToken ct)
    {
        string? note = CleanNote(input.Note, 500);
        if (!input.Approved && note is null)
            throw new PosPaymentException("review_note_required", "Nhập lý do yêu cầu kiểm đếm lại.");

        int employeeId = await db.Shifts.Where(item => item.ShiftId == id)
            .Select(item => (int?)item.EmployeeUserId).SingleOrDefaultAsync(ct) ?? throw Missing();
        if (actor == employeeId)
            throw new PosPaymentException("own_shift_review", "Bạn không thể duyệt ca do mình mở.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockEmployeeAsync(db, employeeId, ct);
        var shift = await db.Shifts.SingleAsync(item => item.ShiftId == id, ct);
        if (shift.Status != Closed || !string.IsNullOrWhiteSpace(shift.ReviewNote) ||
            await VersionAsync(id, ct) != input.Version)
            throw new PosPaymentException("shift_review_changed", "Bàn giao đã thay đổi. Tải lại trước khi duyệt.");

        DateTime now = DateTime.UtcNow;
        shift.ReviewNote = note;
        if (input.Approved)
        {
            shift.Status = Reconciled;
            shift.ReviewedByUserId = actor;
            shift.ReviewedAtUtc = now;
        }
        Log(actor, id, input.Approved ? "ShiftReconciled" : "ShiftRecountRequested", new { note }, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await ReviewDetailAsync(id, ct);
    }

    private static decimal CountedCash(IReadOnlyList<PosShiftCount>? counts)
    {
        if (counts is not { Count: > 0 and <= 9 } ||
            counts.Any(count => count is null || !Denominations.Contains(count.Denomination) || count.Quantity < 0) ||
            counts.Select(count => count.Denomination).Distinct().Count() != counts.Count)
            throw new PosPaymentException("invalid_counts", "Mệnh giá phải hợp lệ và số tờ không được âm hoặc trùng mệnh giá.");
        return counts.Sum(count => (decimal)count.Denomination * count.Quantity);
    }

    /// <summary>Chốt số thu chi của ca đang mở. Nơi gọi giữ khóa ca của nhân viên.</summary>
    private async Task StopSellingAsync(Shift shift, string pendingMessage, DateTime now, CancellationToken ct)
    {
        if (await db.ShowtimeSeats.AnyAsync(seat => seat.HoldUntilUtc > now && seat.HeldByOrderId != null &&
                seat.Order.ShiftId == shift.ShiftId && seat.Order.Status == "Draft", ct) ||
            await db.PendingCounterSales(now).AnyAsync(order => order.ShiftId == shift.ShiftId, ct))
            throw new PosPaymentException("shift_payment_pending", pendingMessage);
        var totals = await TotalsAsync(shift.ShiftId, ct);
        shift.CashReceived = totals.Cash;
        shift.CashRefunded = totals.Refunded;
        shift.ClosedAtUtc = now;
    }

    private async Task ReplaceCountsAsync(int id, IReadOnlyList<PosShiftCount> counts, CancellationToken ct)
    {
        await db.ShiftCashCounts.Where(item => item.ShiftId == id).ExecuteDeleteAsync(ct);
        db.ShiftCashCounts.AddRange(counts.Where(count => count.Quantity > 0).Select(count => new ShiftCashCount
        {
            ShiftId = id, Denomination = count.Denomination, Quantity = count.Quantity
        }));
    }

    internal static Task LockEmployeeAsync(CinemaDbContext database, int employeeId, CancellationToken ct) =>
        PosSeatHoldService.LockResourceAsync(database, $"Cinema.Pos.ShiftEmployee:{employeeId}", ct);

    private IQueryable<Order> PaidOrders(int id) => db.Orders.AsNoTracking().Where(order =>
        order.ShiftId == id && order.PaidAtUtc != null && (order.Status == "Paid" || order.Status == "Refunded"));

    private IQueryable<RefundRequest> CashRefunds(int id) => db.RefundRequests.AsNoTracking().Where(item =>
        item.CashRefundShiftId == id && item.Status == "Refunded" && item.RefundMethod == "Cash" && item.ProcessedAtUtc != null);

    /// <summary>Tiền mặt phải có trong ngăn của ca: quỹ đầu ca cộng tiền đã thu, trừ tiền đã chi hoàn.</summary>
    internal async Task<decimal> ExpectedCashAsync(int id, CancellationToken ct)
    {
        decimal opening = await db.Shifts.Where(shift => shift.ShiftId == id).Select(shift => shift.OpeningCash).SingleAsync(ct);
        var totals = await TotalsAsync(id, ct);
        return opening + totals.Cash - totals.Refunded;
    }

    private async Task<ShiftTotals> TotalsAsync(int id, CancellationToken ct)
    {
        var orders = await PaidOrders(id).GroupBy(_ => 1).Select(group => new
        {
            Count = group.Count(),
            Gross = group.Sum(order => order.TotalAmount ?? 0),
            Cash = group.Sum(order => order.PaymentMethod == "Cash" ? order.TotalAmount ?? 0 : 0),
            Bank = group.Sum(order => order.PaymentMethod == "VietQR" || order.PaymentMethod == "VNPAY" ? order.TotalAmount ?? 0 : 0)
        }).SingleOrDefaultAsync(ct);
        var tickets = await db.Tickets.Where(ticket => ticket.OrderNavigation.ShiftId == id &&
                ticket.OrderNavigation.PaidAtUtc != null &&
                (ticket.OrderNavigation.Status == "Paid" || ticket.OrderNavigation.Status == "Refunded"))
            .GroupBy(_ => 1).Select(group => new { All = group.Count(), Cancelled = group.Count(ticket => ticket.CancelledAtUtc != null) })
            .SingleOrDefaultAsync(ct);
        decimal refunded = await CashRefunds(id).SumAsync(item => item.RefundAmount ?? 0, ct);
        return new(orders?.Count ?? 0, orders?.Gross ?? 0, orders?.Cash ?? 0, orders?.Bank ?? 0, refunded,
            tickets?.All ?? 0, tickets?.Cancelled ?? 0);
    }

    private IQueryable<PosShiftRow> Rows(IQueryable<Shift> query) => query.Select(shift => new PosShiftRow(
        shift.ShiftId, shift.ShiftCode, shift.EmployeeUser.DisplayName, shift.TerminalCode, shift.ShiftLabel,
        shift.WorkDateLocal, Utc(shift.OpenedAtUtc), shift.ClosedAtUtc == null ? null : Utc(shift.ClosedAtUtc.Value),
        shift.Status, shift.CashDifference, shift.ReviewNote,
        shift.Status == Reconciled && db.AuditLogs.Any(log => log.EntityType == ShiftEntity &&
            log.EntityKey == shift.ShiftId.ToString() && log.ActionCode == ClosedOnBehalf)
            ? shift.ReviewedByUser.DisplayName : null,
        shift.ScheduledStartLocal, shift.ScheduledEndLocal));

    private async Task<long> VersionAsync(int id, CancellationToken ct)
    {
        string key = id.ToString(CultureInfo.InvariantCulture);
        return await db.AuditLogs.Where(item => item.EntityType == ShiftEntity && item.EntityKey == key)
            .MaxAsync(item => (long?)item.AuditLogId, ct) ?? 0;
    }

    private void Log(int actor, int id, string action, object details, DateTime now) =>
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, EntityType = ShiftEntity, EntityKey = id.ToString(CultureInfo.InvariantCulture),
            ActionCode = action, OccurredAtUtc = now, DetailsJson = JsonSerializer.Serialize(details)
        });

    private static DateTimeOffset Utc(DateTime value) => new(value, TimeSpan.Zero);
    private static PosPaymentException Missing() => new("shift_not_found", "Không tìm thấy ca.");

    private static string? CleanNote(string? value, int maxLength)
    {
        string? note = value?.Trim();
        if (note?.Length > maxLength)
            throw new PosPaymentException("shift_note_too_long", $"Ghi chú tối đa {maxLength} ký tự.");
        return string.IsNullOrEmpty(note) ? null : note;
    }

    private sealed record ShiftTotals(int Orders, decimal Gross, decimal Cash, decimal Bank, decimal Refunded,
        int Tickets, int CancelledTickets);
}
