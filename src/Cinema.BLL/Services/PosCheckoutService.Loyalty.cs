using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed partial class PosCheckoutService
{
    private async Task<Member?> LockMemberAsync(int? memberId, CancellationToken ct)
    {
        if (memberId is not int id)
            return null;

        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{id}", ct);
        return await db.Members.AsNoTracking().SingleOrDefaultAsync(item => item.MemberId == id && item.IsActive, ct)
            ?? throw new PosPaymentException("member_unavailable", "Thành viên không còn hoạt động. Hãy tra cứu lại.");
    }

    private async Task<decimal> ValidateDiscountAsync(CheckoutOrder order, Member? member, long points,
        decimal ticketTotal, CancellationToken ct)
    {
        if (points == 0)
            return 0;
        if (points < 0 || points % PosMemberPolicy.PointsPerDiscount != 0 || member is null)
            throw new PosPaymentException("invalid_points", "Chọn thành viên và dùng điểm theo bội số 100.");

        decimal discount = PosMemberPolicy.GetDiscount(points);
        if (discount > ticketTotal)
            throw new PosPaymentException("invalid_points", "Ưu đãi điểm chỉ áp dụng trong phạm vi tiền vé.");
        long available = await AvailablePointsAsync(member, order.Id, ct);
        if (points > available)
            throw new PosPaymentException("insufficient_points", "Điểm khả dụng không đủ. Hãy tra cứu thành viên lại.");
        return discount;
    }

    private async Task<long> AvailablePointsAsync(Member member, int? excludeOrderId, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var drafts = db.Orders.AsNoTracking().Where(order => order.Status == "Draft" && order.OrderId != excludeOrderId);
        decimal reserved = 0;
        if (await HasDemoSchemaAsync(ct))
            reserved += await (from attempt in db.PosDemoPayments
                join order in drafts on attempt.OrderId equals order.OrderId
                where attempt.MemberId == member.MemberId && !attempt.Cancelled && attempt.ExpiresAtUtc > now &&
                      attempt.Amount < order.Subtotal
                select order.Subtotal - attempt.Amount - attempt.FreeTicketDiscount).SumAsync(ct);
        if (await HasVnpaySchemaAsync(ct))
            reserved += await (from attempt in db.PosVnpayPayments
                join order in drafts on attempt.OrderId equals order.OrderId
                where attempt.MemberId == member.MemberId && (attempt.State == "Waiting" || attempt.State == "Failed") &&
                      attempt.ExpiresAtUtc > now && attempt.Amount < order.Subtotal
                select order.Subtotal - attempt.Amount - attempt.FreeTicketDiscount).SumAsync(ct);
        return (long)Math.Max(0, member.SpendablePoints - reserved / PosMemberPolicy.DiscountPerPoint);
    }

    private static long PointsForAmount(CheckoutOrder order, decimal amount, decimal freeTicketDiscount)
    {
        decimal points = (order.Subtotal - amount - freeTicketDiscount) / PosMemberPolicy.DiscountPerPoint;
        if (points < 0 || points % PosMemberPolicy.PointsPerDiscount != 0)
            throw new PosPaymentException("price_changed", "Số tiền đã thay đổi. Hãy kiểm tra lượt thanh toán.");
        return (long)points;
    }

    private void RecordPoints(CheckoutOrder order, CheckoutQuote quote, long spent, long earnedTier, long earnedSpendable)
    {
        if (quote.Member is not { } member)
            return;

        if (spent > 0)
            db.PointTransactions.Add(new PointTransaction
            {
                MemberId = member.MemberId, OrderId = order.Id, EntryType = "Redeem",
                SpendablePointsDelta = -spent, CreatedByUserId = order.EmployeeId, Note = "Dùng điểm giảm tiền vé"
            });
        if (earnedTier > 0)
            db.PointTransactions.Add(new PointTransaction
            {
                MemberId = member.MemberId, OrderId = order.Id, EntryType = "Earn",
                TierPointsDelta = earnedTier, SpendablePointsDelta = earnedSpendable,
                CreatedByUserId = order.EmployeeId, Note = "Tích điểm từ tiền vé thực trả"
            });
    }

    private async Task PromoteMemberAsync(Member? member, long earnedTier, CancellationToken ct)
    {
        if (member is null || earnedTier == 0)
            return;
        string tier = PosMemberPolicy.TierFor(member.TierPoints + earnedTier);
        if ((tier == "Diamond" && member.TierCode != "Diamond") || (tier == "Gold" && member.TierCode == "Silver"))
            await db.Members.Where(item => item.MemberId == member.MemberId)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.TierCode, tier), ct);
    }
}
