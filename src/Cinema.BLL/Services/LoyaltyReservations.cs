using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

internal static class LoyaltyReservations
{
    internal static IQueryable<WebVnpayPayment> WebBookings(CinemaDbContext db, int memberId, int? exceptOrderId, DateTime now) =>
        from attempt in db.WebVnpayPayments.AsNoTracking()
        join order in db.Orders.AsNoTracking() on attempt.OrderId equals order.OrderId
        where order.MemberId == memberId && order.OrderId != exceptOrderId && order.Status == "PendingPayment" &&
              order.Showtime.SalesStatus != "Cancelled" && attempt.Purpose == "Booking" &&
              attempt.State == "Waiting" && attempt.ExpiresAtUtc > now
        select attempt;

    internal static async Task<long> AvailablePointsAsync(CinemaDbContext db, Member member, int? exceptOrderId, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var drafts = PosDrafts(db, exceptOrderId);
        decimal reserved = await (from attempt in PosDemo(db, member.MemberId, now)
            join order in drafts on attempt.OrderId equals order.OrderId
            where order.Subtotal > attempt.Amount + attempt.FreeTicketDiscount
            select order.Subtotal - attempt.Amount - attempt.FreeTicketDiscount).SumAsync(ct);
        reserved += await (from attempt in PosBank(db, member.MemberId, now)
            join order in drafts on attempt.OrderId equals order.OrderId
            where order.Subtotal > attempt.Amount + attempt.FreeTicketDiscount
            select order.Subtotal - attempt.Amount - attempt.FreeTicketDiscount).SumAsync(ct);
        long web = await WebBookings(db, member.MemberId, exceptOrderId, now).SumAsync(p => p.BookingPoints, ct);
        return (long)Math.Max(0, member.SpendablePoints - web - reserved / PosMemberPolicy.DiscountPerPoint);
    }

    internal static IQueryable<int?> ReservedRewards(CinemaDbContext db, int memberId, int? exceptOrderId, DateTime now)
    {
        var drafts = PosDrafts(db, exceptOrderId);
        var demo = from attempt in PosDemo(db, memberId, now)
            join order in drafts on attempt.OrderId equals order.OrderId
            where attempt.MemberRewardId != null
            select attempt.MemberRewardId;
        var bank = from attempt in PosBank(db, memberId, now)
            join order in drafts on attempt.OrderId equals order.OrderId
            where attempt.MemberRewardId != null
            select attempt.MemberRewardId;
        return WebBookings(db, memberId, exceptOrderId, now).Where(p => p.BookingMemberRewardId != null)
            .Select(p => p.BookingMemberRewardId).Concat(demo).Concat(bank);
    }

    private static IQueryable<Order> PosDrafts(CinemaDbContext db, int? exceptOrderId) => db.Orders.AsNoTracking()
        .Where(o => o.Status == "Draft" && o.OrderId != exceptOrderId && o.Showtime.SalesStatus != "Cancelled");

    private static IQueryable<PosDemoPayment> PosDemo(CinemaDbContext db, int memberId, DateTime now) => db.PosDemoPayments.AsNoTracking()
        .Where(p => p.MemberId == memberId && !p.Cancelled && p.ExpiresAtUtc > now);

    private static IQueryable<PosVnpayPayment> PosBank(CinemaDbContext db, int memberId, DateTime now) => db.PosVnpayPayments.AsNoTracking()
        .Where(p => p.MemberId == memberId && (p.State == "Waiting" || p.State == "Failed") && p.ExpiresAtUtc > now);
}
