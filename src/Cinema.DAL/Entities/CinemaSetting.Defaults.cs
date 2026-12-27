namespace Cinema.DAL.Entities;

public partial class CinemaSetting
{
    public const string DefaultCinemaName = "Storyline Cinema";
    public const short DefaultSalesCutoffMinutes = 15;

    /// <summary>Bộ mặc định dùng chung khi Admin chưa lưu cấu hình rạp lần nào.</summary>
    public static CinemaSetting CreateDefault() => new()
    {
        CinemaSettingsId = 1,
        CinemaName = DefaultCinemaName,
        Address = "Chưa cấu hình",
        OpensAtLocal = new TimeOnly(8, 0),
        ClosesAtLocal = new TimeOnly(23, 0),
        SeatHoldMinutes = 10,
        SalesCutoffMinutes = DefaultSalesCutoffMinutes,
        RefundCutoffMinutes = 60,
        FixedRefundFee = 10_000m,
        GateOpensBeforeMinutes = 30,
        GateClosesAfterStartMinutes = 15
    };
}
