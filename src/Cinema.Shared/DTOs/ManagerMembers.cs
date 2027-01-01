namespace Cinema.Shared.DTOs;

/// <summary>
/// EarnedPoints = điểm còn lại + điểm đã dùng (tổng điểm tiêu dùng khách đã tích được).
/// RedeemedPoints gồm cả điểm dùng giảm giá vé tại quầy và điểm đổi quyền vé miễn phí.
/// </summary>
public sealed record ManagerMemberRow(int Id, string Code, string Name, string Phone, string Tier,
    decimal TotalSpent, long EarnedPoints, long RedeemedPoints, long SpendablePoints, long TierPoints,
    int AvailableRewards, bool IsActive, string? Email, DateOnly? BirthDate, bool HasWebAccount,
    string? Gender);

/// <summary>
/// Đổi Phone hoặc Email phải kèm Reason; khách có tài khoản web thì thông tin đăng nhập đổi theo.
/// BirthDate null = giữ nguyên, muốn xóa thì gửi ClearBirthDate. Gender null = giữ nguyên, chuỗi rỗng = xóa.
/// </summary>
public sealed record ManagerMemberEdit(string? FullName, DateOnly? BirthDate, string? Phone, string? Email, string? Reason,
    bool ClearBirthDate = false, string? Gender = null);

public sealed record ManagerMemberPage(IReadOnlyList<ManagerMemberRow> Items, int Total, int Page, int Size);

public sealed record ManagerPointEntry(int Id, DateTimeOffset Time, string EntryType, string? OrderCode,
    string? Movie, string? Seats, decimal? OrderTotal, long SpendableDelta, long TierDelta, string? Note);

public sealed record ManagerMemberDetail(ManagerMemberRow Member, IReadOnlyList<ManagerPointEntry> History);

/// <summary>
/// Quy tắc tích điểm hiện hành. Editable = false vì CSDL chưa có bảng lưu cấu hình điểm;
/// tỷ lệ tích điểm đang là hằng số dùng chung với POS (PosMemberPolicy).
/// </summary>
public sealed record ManagerLoyaltyRules(decimal AmountPerPoint, decimal GoldMultiplier, decimal DiamondMultiplier,
    long GoldThreshold, long DiamondThreshold, int PointsPerDiscount, decimal DiscountPerPoint,
    long RewardTicketPoints, int RewardValidDays, bool Editable);

public sealed record ManagerRedeemInput(int MemberId, string? Note);

public sealed record ManagerRedeemResult(int RewardId, long PointsSpent, long SpendablePoints, string Tier,
    DateTimeOffset? ExpiresAt);
