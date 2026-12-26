namespace Cinema.Shared.DTOs;

public static class ManagerShowtimeStatus
{
    public const string Scheduled = "Scheduled";
    public const string OnSale = "OnSale";
    public const string SalesClosed = "SalesClosed";
    public const string SalesEnded = "SalesEnded";
    public const string Cancelled = "Cancelled";

    public static string Display(string status) => status switch
    {
        Scheduled => "Chưa mở bán",
        OnSale => "Đang bán",
        SalesClosed => "Dừng bán",
        SalesEnded => "Hết giờ bán",
        Cancelled => "Đã hủy",
        _ => status
    };
}

/// <summary>
/// Standard/Vip/Sweetbox là giá POS đang thu (đã cộng mọi phụ thu áp dụng).
/// Base* và Surcharge là phần cấu hình riêng cho suất này (null nếu đang dùng giá chung).
/// </summary>
public sealed record ManagerShowtimeRow(int Id, string Code, int AuditoriumId, string Auditorium, int MovieId,
    string Movie, string Format, DateTimeOffset StartsAt, DateTimeOffset EndsAt, DateTimeOffset BusyUntil,
    string SalesStatus, int SoldTickets, int TotalSeats, decimal? Standard, decimal? Vip, decimal? Sweetbox,
    decimal? BaseStandard, decimal? BaseVip, decimal? BaseSweetbox, decimal Surcharge, DateTimeOffset SalesEndAt,
    string? SurchargeName = null)
{
    /// <summary>Quầy và web ngừng bán từ SalesEndAt, dù suất vẫn ở trạng thái mở bán.</summary>
    public string StatusAt(DateTimeOffset now) =>
        SalesStatus == ManagerShowtimeStatus.OnSale && SalesEndAt <= now ? ManagerShowtimeStatus.SalesEnded : SalesStatus;

    public string StatusText => ManagerShowtimeStatus.Display(StatusAt(DateTimeOffset.UtcNow));
}

/// <summary>Suất chưa hủy của một phim hoặc phòng. PaidOrders/PaidAmount là số hóa đơn và số tiền phải hoàn nếu hủy suất.</summary>
public sealed record ManagerUpcomingShowtime(int Id, string Code, string Auditorium, DateTimeOffset StartsAt,
    string SalesStatus, int SoldTickets, int PaidOrders, decimal PaidAmount, string Movie = "");

public sealed record ManagerMovieOption(int Id, string Title, int DurationMinutes, string ReleaseStatus,
    DateOnly? ReleaseDate);

public sealed record ManagerRoomOption(int Id, string Name, bool Supports3D);

public sealed record ManagerShowtimeOptions(IReadOnlyList<ManagerMovieOption> Movies,
    IReadOnlyList<ManagerRoomOption> Rooms, int CleanupMinutes, TimeOnly OpensAt, TimeOnly ClosesAt);

/// <summary>StartsAtLocal là giờ Việt Nam (UTC+7), không kèm múi giờ.</summary>
public sealed record ManagerShowtimeInput(int MovieId, int AuditoriumId, string Format, DateTime StartsAtLocal);

public sealed record ManagerPricingInput(decimal Standard, decimal Vip, decimal Sweetbox, decimal Surcharge,
    string? SurchargeName)
{
    public const int MaxSurchargeNameLength = 120;
}

public sealed record ManagerShowtimeStatusInput(string Status, string? DisruptionReason = null);
