using System.Data;
using System.Globalization;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using static Cinema.Shared.DTOs.PosRefundStatus;

namespace Cinema.BLL.Services;

public sealed class PosOrderService(CinemaDbContext db)
{
    private const int PageSize = 15;
    private const int MaxBatch = 100;

    public async Task<PosOrderPage> ListAsync(PosOrderQuery filter, CancellationToken ct)
    {
        var orders = Invoices();
        if (filter.Search?.Trim() is { Length: > 0 } search)
        {
            Guid? token = OrderTicketQr.TryReadTicket(search, out var qr) ? qr : null;
            int? ticketOrderId = await db.Tickets.AsNoTracking()
                .Where(ticket => ticket.TicketCode == search || token != null && ticket.QrToken == token)
                .Select(ticket => (int?)ticket.OrderId).FirstOrDefaultAsync(ct);
            // Bắp nước mua thêm trên web nằm ở hóa đơn riêng, nên tìm hóa đơn gốc thì hiện kèm.
            orders = orders.Where(row => row.Code.Contains(search) ||
                row.AddOnToCode != null && row.AddOnToCode.Contains(search) ||
                row.Customer != null && row.Customer.Contains(search) ||
                row.Phone != null && row.Phone.Contains(search) ||
                ticketOrderId != null && (row.Id == ticketOrderId || row.AddOnToId == ticketOrderId));
        }
        if (filter.Date is { } date && date > DateOnly.MinValue && date < DateOnly.MaxValue)
        {
            DateTime from = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;
            DateTime to = from.AddDays(1);
            orders = orders.Where(row => row.CreatedAtUtc >= from && row.CreatedAtUtc < to);
        }
        if (!string.IsNullOrWhiteSpace(filter.Payment))
            orders = orders.Where(row => row.Payment == filter.Payment);
        if (filter.Status == Approved)
            orders = orders.Where(row => row.RefundStatus == Approved);
        else if (!string.IsNullOrWhiteSpace(filter.Status))
            orders = orders.Where(row => row.Status == filter.Status);

        int total = await orders.CountAsync(ct);
        int pages = Pages(total);
        int page = Math.Clamp(filter.Page, 1, pages);
        var rows = await orders.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        int awaitingPayout = await Invoices().CountAsync(row => row.RefundStatus == Approved, ct);
        return new(page, pages, total, rows.Select(ToRow).ToArray(), awaitingPayout);
    }

    public async Task<PosOrderDetail> GetAsync(int id, int actor, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockRefundAsync(db, id, ct);
        var row = await Invoices().SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new PosPaymentException("invoice_not_found", "Không tìm thấy hóa đơn.");
        var tickets = await db.Tickets.AsNoTracking().Where(ticket => ticket.OrderId == id)
            .OrderBy(ticket => ticket.SeatCodeAtSale)
            .Select(ticket => new PosOrderTicket(ticket.TicketCode, ticket.QrToken, ticket.SeatCodeAtSale,
                ticket.SeatTypeAtSale, ticket.FacePrice, ticket.PaidAmount ?? ticket.FacePrice,
                ticket.CheckedInAtUtc != null, ticket.CancelledAtUtc != null)).ToListAsync(ct);
        var products = await db.OrderProducts.AsNoTracking().Where(product => product.OrderId == id)
            .OrderBy(product => product.OrderProductId)
            .Select(product => new PosOrderProduct(product.ProductNameAtSale, product.Quantity, product.UnitPrice,
                product.LineAmount ?? product.Quantity * product.UnitPrice, product.FulfilledAtUtc != null)).ToListAsync(ct);
        var refund = await Refunds().Where(item => item.Request.OrderId == id && !item.Request.IsRecordedInstallment &&
                !(item.Request.Status == Expired && item.Request.ReviewNote == RefundPolicy.WithdrawnNote))
            .OrderByDescending(item => item.Request.Status == Approved || item.Request.Status == Pending)
            .ThenByDescending(item => item.Request.RefundRequestId).FirstOrDefaultAsync(ct);
        DateTime now = DateTime.UtcNow;
        var quote = await QuoteAsync(row, now, false, tickets.Count > 0,
            tickets.Any(ticket => ticket.CheckedIn || ticket.Cancelled), products.Any(product => product.Fulfilled), ct,
            alreadyRequested: refund?.Request.Status == Pending,
            disruption: refund?.Request is { IsDisruption: true, Status: Pending or Approved });
        PosRefundQuote? mistakeQuote = null;
        if (refund?.Request.Status is null or Rejected && MistakeDeadline(row) is { } mistakeUntil && now <= mistakeUntil)
        {
            mistakeQuote = await QuoteAsync(row, now, false, tickets.Count > 0,
                tickets.Any(ticket => ticket.CheckedIn || ticket.Cancelled), products.Any(product => product.Fulfilled), ct,
                mistake: true);
            mistakeQuote = mistakeQuote with { RequestUntil = Local(row.StartsAt < mistakeUntil ? row.StartsAt : mistakeUntil) };
        }
        string? settlementBlock = null;
        if (refund?.Request.Status == Approved)
        {
            var payout = await QuoteAsync(row, now, true, tickets.Count > 0,
                tickets.Any(ticket => ticket.CheckedIn || ticket.Cancelled), products.Any(product => product.Fulfilled), ct,
                disruption: refund.Request.IsDisruption);
            if (!payout.Allowed)
                settlementBlock = payout.Detail;
            else if (refund.Request.RefundAmount > 0 && row.Payment == "Cash")
                settlementBlock = await OpenShiftAsync(actor, ct) is int shiftId
                    ? await CashShortageAsync(shiftId, refund.Request.RefundAmount.Value, ct)
                    : "Nhân viên thực chi cần có ca tiền mặt đang mở.";
        }

        await transaction.CommitAsync(ct);
        return new(ToRow(row), row.Phone, row.Cashier, row.Terminal, Local(row.PaidAtUtc), row.Auditorium,
            Local(row.StartsAt), row.Subtotal, row.Discount, row.Received, row.Change,
            tickets, products, quote, refund is null ? null : ToRefund(refund),
            refund?.Request.Status == Approved && settlementBlock is null, settlementBlock,
            CanDeliver(row, refund?.Request.Status) && products.Any(product => !product.Fulfilled),
            row.BankReference?.StartsWith("DEMO-", StringComparison.Ordinal) == true, mistakeQuote);
    }

    public async Task<PosRefundQueue> QueueAsync(int page, int actor, CancellationToken ct)
    {
        var holders = await RefundReviewers.CredentialHoldersAsync(db, actor, ct);
        var requests = Refunds(db.RefundRequests.AsNoTracking().WithoutJoinedAddOns(db))
            .Where(item => item.Request.Status == Pending || item.Request.Status == Approved);
        int count = await requests.CountAsync(ct);
        int pages = Pages(count);
        page = Math.Clamp(page, 1, pages);
        var rows = await requests.OrderBy(item => item.Request.Status == Pending ? 0 : 1)
            .ThenBy(item => item.Request.RefundRequestId).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        int[] orderIds = rows.Where(item => !item.Request.IsDisruption).Select(item => item.Request.OrderId).ToArray();
        var addOns = (await (from payment in db.WebVnpayPayments.AsNoTracking()
            join refund in db.RefundRequests.AsNoTracking() on payment.AddOnOrderId equals (int?)refund.OrderId
            where orderIds.Contains(payment.OrderId) && payment.State == "Paid" && !refund.IsDisruption &&
                (refund.Status == Pending || refund.Status == Approved)
            orderby refund.OrderId
            select new
            {
                TicketOrderId = payment.OrderId, refund.Status, refund.Order.OrderCode, Amount = refund.PaidOrderAmount - refund.RefundFee,
                Products = refund.Order.OrderProducts.Select(line => new { line.ProductNameAtSale, line.Quantity }).ToList()
            }).ToListAsync(ct)).ToLookup(item => (item.TicketOrderId, item.Status));
        return new(page, pages, count, rows.Select(row => ToRefund(row) with
        {
            AddOns = addOns[(row.Request.OrderId, row.Request.Status)].Select(item => new PosRefundAddOn(item.OrderCode,
                string.Join(", ", item.Products.Select(line => $"{line.ProductNameAtSale} ×{line.Quantity}")), item.Amount)).ToArray(),
            ReviewBlock = RefundReviewers.Block(row.Request.RequestedByUserId, actor, holders)
        }).ToArray());
    }

    public Task<int> PendingCountAsync(CancellationToken ct) =>
        db.RefundRequests.AsNoTracking().AwaitingReview(db).CountAsync(ct);

    public async Task<int> RequestAsync(int id, int actor, PosRefundInput input, CancellationToken ct)
    {
        string? reason = Clean(input.Reason, 400);
        string? note = Clean(input.Note, 400);
        if (reason is null)
            throw new PosPaymentException("reason_required", "Nhập lý do hủy vé.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockRefundAsync(db, id, ct);
        var row = await RequireInvoiceAsync(id, ct);
        var active = await db.RefundRequests.AsNoTracking().Active().Where(item => item.OrderId == id)
            .SingleOrDefaultAsync(ct);
        if (active is not null)
        {
            if (active.Status == Pending && active.RequestedByUserId == actor &&
                active.Reason == reason && active.RequestNote == note)
                return active.RefundRequestId;
            throw new PosPaymentException("active_request", "Hóa đơn đã có yêu cầu hoàn tiền. Hãy tải lại.");
        }

        DateTime now = DateTime.UtcNow;
        bool mistake = PosCounterMistake.IsReason(reason) && now <= MistakeDeadline(row);
        var quote = await RequireEligibleAsync(row, now, false, ct, mistake: mistake);
        if (input.ExpectedFee is { } expectedFee && expectedFee != quote.Fee)
            throw new PosPaymentException("fee_changed",
                $"Phí hoàn vừa đổi thành {Money(quote.Fee)} vì đã quá {PosCounterMistake.WindowMinutes} phút sau khi thanh toán hoặc quy định vừa thay đổi. Hãy tải lại.");
        var request = new RefundRequest
        {
            RequestCode = $"HT-{Guid.NewGuid():N}"[..32].ToUpperInvariant(),
            OrderId = id, RequestedByUserId = actor, RequestedAtUtc = now, Status = Pending,
            Reason = reason, RequestNote = note, PaidOrderAmount = row.Total!.Value, RefundFee = quote.Fee
        };
        db.RefundRequests.Add(request);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return request.RefundRequestId;
    }

    public async Task<int> ReviewAsync(int refundId, int actor, PosRefundReview input, CancellationToken ct)
    {
        string? note = Clean(input.Note, 400);
        int id = await db.RefundRequests.Where(item => item.RefundRequestId == refundId)
            .Select(item => item.OrderId).SingleOrDefaultAsync(ct);
        if (id == 0)
            throw new PosPaymentException("refund_not_found", "Không tìm thấy yêu cầu hoàn tiền.");

        var (ticketOrderId, orderIds) = await RefundPolicy.TogetherAsync(db, id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (int orderId in orderIds)
            await LockRefundAsync(db, orderId, ct);
        var request = await FindRequestAsync(id, refundId, ct);
        if (request.Status == Expired)
            throw ClosedRequest(request);
        var holders = await RefundReviewers.CredentialHoldersAsync(db, actor, ct);
        if (RefundReviewers.Block(request.RequestedByUserId, actor, holders) is { } block)
            throw new PosPaymentException("self_review", block);
        if (request.Status == Rejected && !input.Approve || request.Status == Approved && input.Approve)
            return id;
        if (!input.Approve && request.IsDisruption)
            throw new PosPaymentException("disruption_refund", "Khoản hoàn do rạp hủy suất hoặc khóa ghế nên khách luôn được hoàn tiền, không thể từ chối.");
        if (request.Status != Pending && !(request.Status == Approved && !input.Approve))
            throw new PosPaymentException("invalid_review", "Yêu cầu đã đổi trạng thái. Hãy tải lại.");
        if (!input.Approve && note is null)
            throw new PosPaymentException("reason_required", "Nhập lý do từ chối yêu cầu.");

        DateTime now = DateTime.UtcNow;
        // Vé và bắp nước mua thêm trên web được duyệt hoặc từ chối một lần.
        foreach (var item in await RefundPolicy.GroupAsync(db, request, ticketOrderId, orderIds, ct))
        {
            if (RefundReviewers.Block(item.RequestedByUserId, actor, holders) is not null)
                continue;
            if (input.Approve)
                await RequireEligibleAsync(await RequireInvoiceAsync(item.OrderId, ct), now, false, ct,
                    alreadyRequested: true, disruption: item.IsDisruption);
            item.Status = input.Approve ? Approved : Rejected;
            item.ApprovedOrRejectedByUserId = actor;
            item.ReviewedAtUtc = now;
            item.ReviewNote = note;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return id;
    }

    /// <summary>Mọi khoản do rạp gây ra đang chờ mà <paramref name="actor"/> được duyệt (không gồm khoản tự tạo hoặc của người nắm đăng nhập tài khoản này).</summary>
    public async Task<PosRefundPick[]> BatchableAsync(int actor, CancellationToken ct)
    {
        int[] blocked = [actor, .. await RefundReviewers.CredentialHoldersAsync(db, actor, ct)];
        return await db.RefundRequests.AsNoTracking()
            .Where(item => item.Status == Pending && item.IsDisruption && !blocked.Contains(item.RequestedByUserId) &&
                !item.Order.PaymentNeedsReview)
            .OrderBy(item => item.RefundRequestId)
            .Select(item => new PosRefundPick(item.RefundRequestId,
                item.RefundAmount ?? item.PaidOrderAmount - item.RefundFee - item.PriorPaidAmount))
            .ToArrayAsync(ct);
    }

    /// <summary>
    /// Duyệt nhiều khoản do rạp gây ra. Mỗi khoản là một giao dịch riêng, khoản lỗi không làm hỏng các khoản khác.
    /// Yêu cầu do khách tự xin hủy vé phải duyệt từng khoản.
    /// </summary>
    public async Task<PosRefundBatchResult> ApproveBatchAsync(int actor, PosRefundBatch input, CancellationToken ct)
    {
        int[] ids = (input?.Ids ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaxBatch)
            throw new PosPaymentException("invalid_batch", $"Chọn từ 1 đến {MaxBatch} khoản hoàn cho mỗi lần duyệt.");
        var requests = await db.RefundRequests.AsNoTracking().Where(item => ids.Contains(item.RefundRequestId))
            .Select(item => new { item.RefundRequestId, item.IsDisruption, item.Order.OrderCode })
            .ToDictionaryAsync(item => item.RefundRequestId, ct);

        int approved = 0;
        var failures = new List<PosRefundBatchFailure>();
        foreach (int id in ids)
        {
            requests.TryGetValue(id, out var request);
            string code = request?.OrderCode ?? "?";
            if (request is { IsDisruption: false })
            {
                failures.Add(new(id, code, "Khách tự xin hủy vé nên phải duyệt riêng từng khoản."));
                continue;
            }
            try
            {
                await ReviewAsync(id, actor, new(true, null), ct);
                approved++;
            }
            catch (PosPaymentException ex)
            {
                failures.Add(new(id, code, ex.Message));
            }
            db.ChangeTracker.Clear();
        }
        return new(approved, failures);
    }

    /// <summary>Còn Quản lý khác đang hoạt động được duyệt khoản hoàn do <paramref name="actor"/> tạo không.</summary>
    public Task<bool> HasOtherReviewerAsync(int actor, CancellationToken ct) =>
        RefundReviewers.AnyForAsync(db, actor, ct);

    public async Task SettleAsync(int id, int actor, PosRefundPayout input, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await PosShiftService.LockEmployeeAsync(db, actor, ct);
        await LockRefundAsync(db, id, ct);
        var request = await FindRequestAsync(id, input.RefundId, ct);
        if (request.Status == Expired)
            throw ClosedRequest(request);
        if (request.Status == Refunded)
            return;
        if (request.Status != Approved)
            throw new PosPaymentException("not_approved", "Cần quản lý duyệt yêu cầu trước khi ghi nhận hoàn tiền.");
        if (request.DisruptedByUserId != null && !input.ConfirmedPriorPayout)
            throw new PosPaymentException("payout_reconciliation", "Rạp đã hủy suất hoặc khóa ghế. Đối chiếu khoản đã duyệt với chứng từ trước khi xác nhận.");

        // Use the same order of resource locks as checkout before reading data under serializable isolation.
        await PosSeatHoldService.LockResourceAsync(db, "Cinema.Pos.Concessions", ct);
        var row = await RequireInvoiceAsync(id, ct);
        if (row.ShowtimeId is int showtimeId)
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.SeatAvailability:{showtimeId}", ct);
        if (row.MemberId is int memberId)
            await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{memberId}", ct);

        DateTime now = DateTime.UtcNow;
        await RequireEligibleAsync(row, now, true, ct, disruption: request.IsDisruption);
        string? reference = Clean(input.BankReference, 100);
        if (request.RefundAmount > 0)
        {
            request.RefundMethod = row.Payment;
            switch (request.RefundMethod)
            {
                case "Cash":
                    request.CashRefundShiftId = await OpenShiftAsync(actor, ct)
                        ?? throw new PosPaymentException("shift_required", "Nhân viên thực chi cần có ca tiền mặt đang mở.");
                    if (await CashShortageAsync(request.CashRefundShiftId.Value, request.RefundAmount.Value, ct) is { } shortage)
                        throw new PosPaymentException("insufficient_cash", shortage);
                    break;
                case "VietQR":
                case "VNPAY":
                    if (reference is null)
                        throw new PosPaymentException("reference_required", "Nhập mã giao dịch của khoản tiền đã hoàn.");
                    if (await db.RefundRequests.AnyAsync(item => item.BankRefundReference == reference, ct))
                        throw new PosPaymentException("reference_used", "Mã giao dịch hoàn tiền đã được sử dụng.");
                    request.BankRefundReference = reference;
                    break;
                default:
                    throw new PosPaymentException("payment_unsupported", "Phương thức thanh toán gốc chưa hỗ trợ hoàn tiền.");
            }
        }

        request.Status = Refunded;
        request.ProcessedByUserId = actor;
        request.ProcessedAtUtc = now;
        request.IsRecordedInstallment = request.DisruptedByUserId != null && request.RefundFee > 0;
        await db.SaveChangesAsync(ct);
        if (request.IsRecordedInstallment)
        {
            RefundPolicy.QueueDisruption(db, id, request.PaidOrderAmount, request.DisruptedByUserId!.Value, now,
                $"Hoàn phần còn lại sau khi đối soát {request.RequestCode}.", request);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return;
        }
        await db.Orders.Where(order => order.OrderId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(order => order.Status, Refunded), ct);
        await db.Tickets.Where(ticket => ticket.OrderId == id && ticket.CancelledAtUtc == null && ticket.CheckedInAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(ticket => ticket.CancelledAtUtc, (DateTime?)now), ct);

        await RestoreInventoryAndPointsAsync(id, row.MemberId, request.RequestCode, actor, now, ct);
        await db.CustomerVouchers.Where(voucher => voucher.UsedByOrderId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(voucher => voucher.UsedByOrderId, (int?)null), ct);
        await transaction.CommitAsync(ct);
    }

    public async Task MarkProductsDeliveredAsync(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockRefundAsync(db, id, ct);
        var row = await RequireInvoiceAsync(id, ct);
        if (!CanDeliver(row, row.RefundStatus))
            throw new PosPaymentException("delivery_blocked", "Chỉ xác nhận giao bắp nước cho hóa đơn đã thanh toán và chưa được giữ để hoàn tiền.");
        await db.OrderProducts.Where(product => product.OrderId == id && product.FulfilledAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(product => product.FulfilledAtUtc, (DateTime?)DateTime.UtcNow), ct);
        await transaction.CommitAsync(ct);
    }

    internal static Task LockRefundAsync(CinemaDbContext database, int id, CancellationToken ct) =>
        PosSeatHoldService.LockResourceAsync(database, $"Cinema.Pos.Refund:{id}", ct);

    private static bool CanDeliver(Invoice row, string? refundStatus) =>
        row.Status == "Paid" && !row.ShowtimeCancelled && !row.Disrupted && refundStatus is not (Pending or Approved);

    private static PosPaymentException ClosedRequest(RefundRequest request) => new("refund_expired",
        RefundPolicy.IsWithdrawn(request) ? "Khách đã rút yêu cầu hoàn tiền này. Hãy tải lại." : "Yêu cầu này không còn hiệu lực. Hãy tải lại.");

    private async Task RestoreInventoryAndPointsAsync(int id, int? memberId, string requestCode,
        int actor, DateTime now, CancellationToken ct)
    {
        // The stock ledger only returns quantities previously debited by a sale.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.StockMovements (ProductId, OrderProductId, MovementType, QuantityDelta, Note, CreatedByUserId)
            SELECT sale.ProductId, sale.OrderProductId, 'Return', -sale.QuantityDelta, {requestCode}, {actor}
            FROM dbo.StockMovements AS sale
            JOIN dbo.OrderProducts AS line ON line.OrderProductId = sale.OrderProductId
            WHERE line.OrderId = {id} AND line.FulfilledAtUtc IS NULL AND sale.MovementType = 'Sale'
              AND NOT EXISTS (SELECT 1 FROM dbo.StockMovements AS refunded
                  WHERE refunded.OrderProductId = sale.OrderProductId AND refunded.MovementType = 'Return');
            """, ct);

        if (memberId is not int member)
            return;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE reward
            SET Status = 'Revoked', RevokedAtUtc = {now}
            FROM dbo.MemberRewards AS reward
            JOIN dbo.Tickets AS ticket ON ticket.MemberRewardId = reward.MemberRewardId
            WHERE ticket.OrderId = {id} AND reward.Status = 'Used';

            INSERT dbo.PointTransactions
                (MemberId, OrderId, EntryType, TierPointsDelta, SpendablePointsDelta,
                 SourcePointTransactionId, Note, CreatedByUserId)
            SELECT source.MemberId, {id}, CASE WHEN source.EntryType = 'Earn' THEN 'Reverse' ELSE 'Restore' END,
                   -source.TierPointsDelta, -source.SpendablePointsDelta, source.PointTransactionId, {requestCode}, {actor}
            FROM dbo.PointTransactions AS source
            WHERE ((source.OrderId = {id} AND source.EntryType = 'Earn')
                OR (source.EntryType = 'Redeem' AND
                    (EXISTS (SELECT 1 FROM dbo.MemberRewards AS reward JOIN dbo.Tickets AS ticket
                         ON ticket.MemberRewardId = reward.MemberRewardId
                         WHERE reward.SourcePointTransactionId = source.PointTransactionId AND ticket.OrderId = {id})
                     OR (source.OrderId = {id} AND NOT EXISTS (SELECT 1 FROM dbo.MemberRewards AS reward
                         WHERE reward.SourcePointTransactionId = source.PointTransactionId)))))
              AND NOT EXISTS (SELECT 1 FROM dbo.PointTransactions AS reversal
                  WHERE reversal.SourcePointTransactionId = source.PointTransactionId);
            """, ct);
        long tierPoints = await db.Members.Where(item => item.MemberId == member).Select(item => item.TierPoints).SingleAsync(ct);
        await db.Members.Where(item => item.MemberId == member)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.TierCode, PosMemberPolicy.TierFor(tierPoints)), ct);
    }

    private async Task<PosRefundQuote> RequireEligibleAsync(Invoice row, DateTime now, bool settling, CancellationToken ct,
        bool alreadyRequested = false, bool disruption = false, bool mistake = false)
    {
        int id = row.Id;
        var tickets = db.Tickets.Where(ticket => ticket.OrderId == id);
        var quote = await QuoteAsync(row, now, settling, row.TicketCount > 0,
            await tickets.AnyAsync(ticket => ticket.CheckedInAtUtc != null || ticket.CancelledAtUtc != null, ct),
            await db.OrderProducts.AnyAsync(product => product.OrderId == id && product.FulfilledAtUtc != null, ct), ct,
            alreadyRequested, disruption, mistake);
        if (!quote.Allowed)
            throw new PosPaymentException("refund_ineligible", quote.Detail);
        return quote;
    }

    private async Task<PosRefundQuote> QuoteAsync(Invoice row, DateTime now, bool settling,
        bool hasTickets, bool hasUsedTickets, bool hasDeliveredProducts, CancellationToken ct,
        bool alreadyRequested = false, bool disruption = false, bool mistake = false)
    {
        var setting = await db.CinemaSettings.AsNoTracking().SingleOrDefaultAsync(ct) ?? CinemaSetting.CreateDefault();
        decimal paid = row.Total ?? 0;
        decimal fee = disruption || mistake || row.IsAddOn ? 0 : RefundPolicy.Fee(paid, row.TicketCount, setting.FixedRefundFee);
        DateTime? deadline = settling || disruption || alreadyRequested ? null : row.StartsAt?.AddMinutes(mistake ? 0 : -setting.RefundCutoffMinutes);
        string? block = row.Status != "Paid" ? "Chỉ hoàn cho hóa đơn đã thanh toán." :
            row.SoldAtCounter && row.ShowtimeId is null ? "Hóa đơn chỉ mua bắp nước tại quầy nên không hoàn tiền trên app." :
            (!hasTickets && !row.IsAddOn) || row.StartsAt is null ? "Hóa đơn không có vé hoặc giao dịch bắp nước thuộc suất chiếu." :
            !disruption && row.ShowtimeCancelled ? "Suất chiếu đã hủy. Quản lý xử lý hoàn theo luồng sự cố." :
            !disruption && hasUsedTickets ? "Hóa đơn có vé đã qua cổng hoặc đã hủy." :
            !disruption && hasDeliveredProducts ? "Hóa đơn có bắp nước đã giao." :
            now >= deadline ? mistake ? "Suất chiếu đã bắt đầu nên không gửi được yêu cầu hoàn."
                : $"Đã qua hạn gửi yêu cầu hoàn ({Local(deadline):HH:mm dd/MM/yyyy})." :
            paid > fee && row.Payment is not ("Cash" or "VietQR" or "VNPAY")
                ? "Phương thức thanh toán gốc chưa hỗ trợ hoàn tiền." : null;
        return new(block is null, block ?? "Đủ điều kiện hoàn toàn bộ hóa đơn.", Local(deadline), fee, paid - fee);
    }

    /// <summary>Hạn gửi yêu cầu với lý do quầy bán nhầm. Chỉ áp dụng cho hóa đơn bán tại quầy.</summary>
    private static DateTime? MistakeDeadline(Invoice row) =>
        row.SoldAtCounter ? row.PaidAtUtc?.AddMinutes(PosCounterMistake.WindowMinutes) : null;

    /// <summary>Trả về lời báo thiếu tiền khi tiền phải có trong ca không đủ để chi, hoặc null khi đủ.</summary>
    private async Task<string?> CashShortageAsync(int shiftId, decimal amount, CancellationToken ct)
    {
        decimal available = await new PosShiftService(db).ExpectedCashAsync(shiftId, ct);
        return available >= amount ? null
            : $"Ca của bạn chỉ có {Money(available)} tiền mặt, còn thiếu {Money(amount - available)} để chi {Money(amount)}. " +
                "Hãy chờ thu thêm hoặc nhờ quầy khác chi.";
    }

    private static string Money(decimal value) => $"{value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} đ";

    private Task<int?> OpenShiftAsync(int actor, CancellationToken ct) =>
        db.Shifts.Where(shift => shift.EmployeeUserId == actor && shift.Status == "Open")
            .Select(shift => (int?)shift.ShiftId).SingleOrDefaultAsync(ct);

    private async Task<Invoice> RequireInvoiceAsync(int id, CancellationToken ct) =>
        await Invoices().SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new PosPaymentException("invoice_not_found", "Không tìm thấy hóa đơn.");

    private async Task<RefundRequest> FindRequestAsync(int id, int refundId, CancellationToken ct) =>
        await db.RefundRequests.SingleOrDefaultAsync(item => item.OrderId == id && item.RefundRequestId == refundId, ct)
            ?? throw new PosPaymentException("refund_not_found", "Không tìm thấy yêu cầu hoàn tiền.");

    private IQueryable<Invoice> Invoices() =>
        from order in db.Orders.AsNoTracking()
        where !order.PaymentNeedsReview && (order.Status == "Paid" || order.Status == Refunded)
        join member in db.Members on order.MemberId equals (int?)member.MemberId into members
        from member in members.DefaultIfEmpty()
        join showtime in db.Showtimes on order.ShowtimeId equals (int?)showtime.ShowtimeId into showtimes
        from showtime in showtimes.DefaultIfEmpty()
        select new Invoice
        {
            Id = order.OrderId, Code = order.OrderCode, CreatedAtUtc = order.CreatedAtUtc, PaidAtUtc = order.PaidAtUtc,
            Subtotal = order.Subtotal, Discount = order.RewardDiscount, Received = order.CashReceived, Change = order.CashChange,
            BankReference = order.BankReference, Payment = order.PaymentMethod, Total = order.TotalAmount,
            // These foreign keys participate in EF alternate keys, but are nullable in SQL.
            Status = order.Status, ShowtimeId = showtime == null ? null : showtime.ShowtimeId,
            MemberId = member == null ? null : member.MemberId,
            Customer = member == null ? null : member.FullName, Phone = member == null ? null : member.Phone,
            Cashier = order.CreatedByUser.DisplayName, Terminal = order.ShiftId == null ? null : order.Shift.TerminalCode,
            Movie = showtime == null ? null : showtime.Movie.Title,
            Auditorium = showtime == null ? null : showtime.Auditorium.AuditoriumName,
            StartsAt = showtime == null ? null : showtime.StartsAtUtc,
            ShowtimeCancelled = showtime != null && showtime.SalesStatus == "Cancelled",
            Disrupted = db.RefundRequests.Any(item => item.OrderId == order.OrderId && item.IsDisruption &&
                (item.Status == Pending || item.Status == Approved)),
            TicketCount = db.Tickets.Count(ticket => ticket.OrderId == order.OrderId),
            SoldAtCounter = order.SalesChannel == "POS",
            PayoutDue = db.RefundRequests.Where(item => item.OrderId == order.OrderId && !item.IsRecordedInstallment &&
                item.Status == Approved).Select(item => item.RefundAmount).FirstOrDefault(),
            IsAddOn = db.WebVnpayPayments.Any(payment => payment.AddOnOrderId == order.OrderId && payment.State == "Paid"),
            AddOnToId = db.WebVnpayPayments.Where(payment => payment.AddOnOrderId == order.OrderId && payment.State == "Paid")
                .Select(payment => (int?)payment.OrderId).FirstOrDefault(),
            AddOnToCode = (from payment in db.WebVnpayPayments
                join original in db.Orders on payment.OrderId equals original.OrderId
                where payment.AddOnOrderId == order.OrderId && payment.State == "Paid"
                select original.OrderCode).FirstOrDefault(),
            RefundStatus = db.RefundRequests.Where(item => item.OrderId == order.OrderId && !item.IsRecordedInstallment &&
                    !(item.Status == Expired && item.ReviewNote == RefundPolicy.WithdrawnNote))
                .OrderByDescending(item => item.Status == Approved || item.Status == Pending)
                .ThenByDescending(item => item.RefundRequestId).Select(item => item.Status).FirstOrDefault()
        };

    private IQueryable<RefundRow> Refunds() => Refunds(db.RefundRequests.AsNoTracking());

    private IQueryable<RefundRow> Refunds(IQueryable<RefundRequest> requests) =>
        from item in requests
        join showtime in db.Showtimes on item.Order.ShowtimeId equals (int?)showtime.ShowtimeId into showtimes
        from showtime in showtimes.DefaultIfEmpty()
        where !item.Order.PaymentNeedsReview
        select new RefundRow
        {
            Request = item, OrderCode = item.Order.OrderCode, Payment = item.Order.PaymentMethod,
            StartsAt = showtime == null ? null : showtime.StartsAtUtc,
            // Yêu cầu có lý do này nhưng gửi muộn vẫn bị tính phí nên không phải "Quầy bán nhầm".
            IsCounterMistake = !item.IsDisruption && item.RefundFee == 0 && item.Order.SalesChannel == "POS" &&
                (item.Reason == PosCounterMistake.WrongShowtime || item.Reason == PosCounterMistake.WrongSeat) &&
                item.Order.PaidAtUtc != null &&
                item.RequestedAtUtc <= item.Order.PaidAtUtc.Value.AddMinutes(PosCounterMistake.WindowMinutes),
            Requester = item.RequestedByUser.RoleCode == "Customer" && item.RequestedByUser.Member != null
                ? item.RequestedByUser.Member.FullName : item.RequestedByUser.DisplayName,
            Reviewer = item.ApprovedOrRejectedByUserId == null ? null : item.ApprovedOrRejectedByUser.DisplayName,
            Processor = item.ProcessedByUserId == null ? null : item.ProcessedByUser.DisplayName
        };

    private static PosOrderRow ToRow(Invoice row) => new(row.Id, row.Code,
        Local(row.CreatedAtUtc)!.Value, row.Customer, row.Movie, row.TicketCount, row.Total ?? 0,
        row.Payment, row.Status, row.RefundStatus, row.PayoutDue, row.AddOnToCode);

    private static PosRefundSummary ToRefund(RefundRow row) => new(row.Request.RefundRequestId, row.Request.OrderId,
        row.Request.RequestCode, row.OrderCode, row.Request.Status, row.Request.RequestedByUserId, row.Requester,
        Local(row.Request.RequestedAtUtc)!.Value, row.Request.Reason, row.Request.RequestNote, row.Reviewer,
        Local(row.Request.ReviewedAtUtc), row.Request.ReviewNote, row.Request.PaidOrderAmount, row.Request.RefundFee,
        row.Request.RefundAmount ?? row.Request.PaidOrderAmount - row.Request.RefundFee - row.Request.PriorPaidAmount, row.Payment, Local(row.StartsAt),
        row.Processor, Local(row.Request.ProcessedAtUtc), row.Request.BankRefundReference,
        row.Request.DisruptedByUserId != null && row.Request.Status == Approved,
        row.Request.PriorRefundRequestId, row.Request.PriorPaidAmount, row.Request.IsDisruption, row.IsCounterMistake);

    private static int Pages(int count) => Math.Max(1, (int)Math.Ceiling((double)count / PageSize));

    private static DateTimeOffset? Local(DateTime? utc) => utc is { } value
        ? new DateTimeOffset(value, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset) : null;

    private static string? Clean(string? value, int maxLength)
    {
        value = value?.Trim();
        if (value?.Length > maxLength)
            throw new PosPaymentException("value_too_long", $"Nội dung tối đa {maxLength} ký tự.");
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private sealed class Invoice
    {
        public int Id { get; init; }
        public required string Code { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public DateTime? PaidAtUtc { get; init; }
        public decimal Subtotal { get; init; }
        public decimal Discount { get; init; }
        public decimal? Received { get; init; }
        public decimal? Change { get; init; }
        public string? BankReference { get; init; }
        public string? Payment { get; init; }
        public decimal? Total { get; init; }
        public required string Status { get; init; }
        public int? ShowtimeId { get; init; }
        public int? MemberId { get; init; }
        public string? Customer { get; init; }
        public string? Phone { get; init; }
        public required string Cashier { get; init; }
        public string? Terminal { get; init; }
        public string? Movie { get; init; }
        public string? Auditorium { get; init; }
        public DateTime? StartsAt { get; init; }
        public int TicketCount { get; init; }
        public bool IsAddOn { get; init; }
        public int? AddOnToId { get; init; }
        public string? AddOnToCode { get; init; }
        public bool SoldAtCounter { get; init; }
        public decimal? PayoutDue { get; init; }
        public bool ShowtimeCancelled { get; init; }
        public bool Disrupted { get; init; }
        public string? RefundStatus { get; init; }
    }

    private sealed class RefundRow
    {
        public required RefundRequest Request { get; init; }
        public required string OrderCode { get; init; }
        public bool IsCounterMistake { get; init; }
        public string? Payment { get; init; }
        public DateTime? StartsAt { get; init; }
        public required string Requester { get; init; }
        public string? Reviewer { get; init; }
        public string? Processor { get; init; }
    }
}
