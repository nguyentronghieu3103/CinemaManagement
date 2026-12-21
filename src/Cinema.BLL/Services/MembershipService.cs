using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

/// <summary>Đọc từ mục "Loyalty" trong appsettings.json của Cinema.Web.</summary>
public sealed class LoyaltyRewardOptions
{
    /// <summary>Số điểm tiêu dùng để đổi một quyền vé miễn phí.</summary>
    public long RewardTicketPoints { get; set; } = 1000;

    /// <summary>Số ngày hiệu lực của quyền vé kể từ lúc đổi. 0 = không hết hạn.</summary>
    public int RewardValidDays { get; set; } = 90;
}

public sealed class MembershipService(MemberLoyaltyRepository members, CinemaDbContext db, LoyaltyRewardOptions options)
{
    private static readonly string[] Tiers = { "Silver", "Gold", "Diamond" };

    public Task<ManagerMemberPage> ListAsync(string? search, string? tier, int page, int size, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(tier) && !Tiers.Contains(tier))
            throw BusinessRuleException.Invalid("invalid_tier", "Hạng thẻ không hợp lệ.");
        return members.PageAsync(search?.Trim(), string.IsNullOrWhiteSpace(tier) ? null : tier,
            Math.Clamp(page, 1, 100_000), Math.Clamp(size, 1, 100), ct);
    }

    public async Task<ManagerMemberDetail> DetailAsync(int id, CancellationToken ct)
    {
        var row = await members.RowAsync(id, ct)
            ?? throw BusinessRuleException.NotFound("member_not_found", "Không tìm thấy thành viên.");
        var history = await members.HistoryAsync(id, 100, ct);
        var orderIds = history.Where(entry => entry.OrderId is not null).Select(entry => entry.OrderId!.Value)
            .Distinct().ToArray();
        var orders = orderIds.Length == 0
            ? new Dictionary<int, PointOrderFact>()
            : await members.OrdersAsync(orderIds, ct);

        return new ManagerMemberDetail(row, history.Select(entry =>
        {
            PointOrderFact? order = entry.OrderId is int orderId && orders.TryGetValue(orderId, out var found) ? found : null;
            return new ManagerPointEntry(entry.Id,
                new DateTimeOffset(DateTime.SpecifyKind(entry.CreatedAtUtc, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset),
                entry.EntryType, order?.OrderCode, order?.Movie, order?.Seats, order?.Total,
                entry.SpendableDelta, entry.TierDelta, entry.Note);
        }).ToList());
    }

    public ManagerLoyaltyRules Rules() => new(
        AmountPerPoint: 1_000m,
        GoldMultiplier: 1.2m,
        DiamondMultiplier: 1.5m,
        GoldThreshold: PosMemberPolicy.GoldThreshold,
        DiamondThreshold: PosMemberPolicy.DiamondThreshold,
        PointsPerDiscount: PosMemberPolicy.PointsPerDiscount,
        DiscountPerPoint: PosMemberPolicy.DiscountPerPoint,
        RewardTicketPoints: options.RewardTicketPoints,
        RewardValidDays: options.RewardValidDays,
        Editable: false);

    /// <summary>
    /// Trừ điểm tiêu dùng (dòng Redeem trong sổ điểm) và cấp một quyền vé miễn phí theo hạng hiện tại.
    /// Khóa cùng khóa thành viên mà POS dùng khi thanh toán để không trừ điểm chồng nhau.
    /// </summary>
    public async Task<ManagerRedeemResult> RedeemAsync(int actor, ManagerRedeemInput input, CancellationToken ct)
    {
        if (input is null || input.MemberId <= 0)
            throw BusinessRuleException.Invalid("invalid_member", "Chưa chọn thành viên.");
        long cost = options.RewardTicketPoints;
        if (cost <= 0)
            throw new BusinessRuleException("reward_disabled", "Chưa cấu hình số điểm đổi vé (Loyalty:RewardTicketPoints).");
        string note = string.IsNullOrWhiteSpace(input.Note) ? "Đổi điểm lấy quyền vé miễn phí" : input.Note.Trim();
        if (note.Length > 400)
            note = note[..400];

        await using var transaction = await members.BeginTransactionAsync(ct);
        await PosSeatHoldService.LockResourceAsync(db, $"Cinema.Pos.Member:{input.MemberId}", ct);

        var member = await members.MemberAsync(input.MemberId, ct)
            ?? throw BusinessRuleException.NotFound("member_not_found", "Không tìm thấy thành viên.");
        if (!member.IsActive)
            throw new BusinessRuleException("member_inactive", "Thành viên đã ngừng hoạt động.");
        long available = await LoyaltyReservations.AvailablePointsAsync(db, member, null, ct);
        if (available < cost)
            throw new BusinessRuleException("insufficient_points",
                $"Cần {cost:N0} điểm để đổi vé, thành viên hiện có {available:N0} điểm khả dụng.");

        var entry = new PointTransaction
        {
            MemberId = member.MemberId,
            EntryType = "Redeem",
            TierPointsDelta = 0,
            SpendablePointsDelta = -cost,
            Note = note,
            CreatedByUserId = actor
        };
        members.Add(entry);
        await members.SaveAsync(ct);

        DateTime now = DateTime.UtcNow;
        DateTime? expires = options.RewardValidDays > 0
            ? now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)).AddDays(options.RewardValidDays)
            : null;
        var reward = new MemberReward
        {
            MemberId = member.MemberId,
            SourcePointTransactionId = entry.PointTransactionId,
            SourceEntryType = "Redeem",
            RedeemedTierCode = member.TierCode,
            Status = "Available",
            ExpiresAtUtc = expires
        };
        members.Add(reward);
        await members.SaveAsync(ct);
        await transaction.CommitAsync(ct);

        return new ManagerRedeemResult(reward.MemberRewardId, cost, member.SpendablePoints - cost, member.TierCode,
            expires is { } value
                ? new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)).ToOffset(CinemaLocalTime.Offset)
                : null);
    }
}
