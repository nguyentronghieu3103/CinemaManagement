using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cinema.DAL.Repositories;

public sealed record PointFact(int Id, DateTime CreatedAtUtc, string EntryType, int? OrderId,
    long SpendableDelta, long TierDelta, string? Note);

public sealed record PointOrderFact(int OrderId, string OrderCode, decimal? Total, string? Movie, string Seats);

public sealed class MemberLoyaltyRepository(CinemaDbContext db)
{
    public async Task<ManagerMemberPage> PageAsync(string? search, string? tier, int page, int size, CancellationToken ct)
    {
        var query = db.Members.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(member => member.FullName.Contains(search) || member.Phone.Contains(search) ||
                member.MemberCode.Contains(search) || (member.Email != null && member.Email.Contains(search)));
        if (!string.IsNullOrEmpty(tier))
            query = query.Where(member => member.TierCode == tier);

        int total = await query.CountAsync(ct);
        var items = await Rows(query.OrderBy(member => member.FullName).ThenBy(member => member.MemberId)
            .Skip((page - 1) * size).Take(size)).ToListAsync(ct);
        return new ManagerMemberPage(items, total, page, size);
    }

    public Task<ManagerMemberRow?> RowAsync(int id, CancellationToken ct) =>
        Rows(db.Members.AsNoTracking().Where(member => member.MemberId == id)).SingleOrDefaultAsync(ct);

    public Task<Member?> MemberAsync(int id, CancellationToken ct) =>
        db.Members.AsNoTracking().SingleOrDefaultAsync(member => member.MemberId == id, ct);

    public Task<List<PointFact>> HistoryAsync(int memberId, int take, CancellationToken ct) =>
        db.PointTransactions.AsNoTracking()
            .Where(entry => entry.MemberId == memberId)
            .OrderByDescending(entry => entry.CreatedAtUtc).ThenByDescending(entry => entry.PointTransactionId)
            .Take(take)
            .Select(entry => new PointFact(entry.PointTransactionId, entry.CreatedAtUtc, entry.EntryType,
                entry.OrderId, entry.SpendablePointsDelta, entry.TierPointsDelta, entry.Note))
            .ToListAsync(ct);

    public async Task<Dictionary<int, PointOrderFact>> OrdersAsync(IReadOnlyCollection<int> orderIds, CancellationToken ct)
    {
        var orders = await db.Orders.AsNoTracking()
            .Where(order => orderIds.Contains(order.OrderId))
            .Select(order => new
            {
                order.OrderId,
                order.OrderCode,
                order.TotalAmount,
                Movie = db.Showtimes.Where(showtime => showtime.ShowtimeId == order.ShowtimeId)
                    .Select(showtime => showtime.Movie.Title).FirstOrDefault()
            })
            .ToListAsync(ct);
        var seats = await db.Tickets.AsNoTracking()
            .Where(ticket => orderIds.Contains(ticket.OrderId))
            .Select(ticket => new { ticket.OrderId, ticket.SeatCodeAtSale })
            .ToListAsync(ct);
        var seatsByOrder = seats.GroupBy(item => item.OrderId)
            .ToDictionary(group => group.Key, group => string.Join(", ", group.Select(item => item.SeatCodeAtSale)));

        return orders.ToDictionary(order => order.OrderId, order => new PointOrderFact(order.OrderId,
            order.OrderCode, order.TotalAmount, order.Movie,
            seatsByOrder.TryGetValue(order.OrderId, out var codes) ? codes : string.Empty));
    }

    public void Add(PointTransaction entry) => db.PointTransactions.Add(entry);

    public void Add(MemberReward reward) => db.MemberRewards.Add(reward);

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct) =>
        db.Database.BeginTransactionAsync(ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private IQueryable<ManagerMemberRow> Rows(IQueryable<Member> query) =>
        query.Select(member => new
            {
                member.MemberId, member.MemberCode, member.FullName, member.Phone, member.TierCode,
                member.SpendablePoints, member.TierPoints, member.IsActive, member.Email, member.BirthDate,
                member.GenderCode,
                HasWebAccount = member.UserAccountId != null,
                Spent = db.Orders.Where(order => order.MemberId == member.MemberId && order.Status == "Paid")
                    .Sum(order => order.TotalAmount ?? 0),
                Redeemed = db.PointTransactions.Where(entry => entry.MemberId == member.MemberId &&
                        (entry.EntryType == "Redeem" || entry.EntryType == "Restore"))
                    .Sum(entry => entry.SpendablePointsDelta),
                Rewards = db.MemberRewards.Count(reward => reward.MemberId == member.MemberId &&
                    reward.Status == "Available" &&
                    (reward.ExpiresAtUtc == null || reward.ExpiresAtUtc > DateTime.UtcNow))
            })
            .Select(item => new ManagerMemberRow(item.MemberId, item.MemberCode, item.FullName, item.Phone,
                item.TierCode, item.Spent, item.SpendablePoints - item.Redeemed, -item.Redeemed,
                item.SpendablePoints, item.TierPoints, item.Rewards, item.IsActive,
                item.Email, item.BirthDate, item.HasWebAccount, item.GenderCode));
}
