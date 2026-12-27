using Cinema.DAL.Data;
using Cinema.DAL.Entities;

namespace Cinema.BLL.Services;

/// <summary>Đơn quầy chỉ có bắp nước, không gắn suất chiếu và ghế. Món được giữ trong thời gian ngắn để thanh toán.</summary>
internal static class PosCounterSale
{
    internal const int HoldMinutes = 10;

    internal static DateTime ExpiresAt(DateTime createdAtUtc) => createdAtUtc.AddMinutes(HoldMinutes);

    /// <summary>Đơn chỉ bắp nước còn trong hạn thanh toán.</summary>
    internal static IQueryable<Order> PendingCounterSales(this CinemaDbContext db, DateTime now)
    {
        DateTime earliest = now.AddMinutes(-HoldMinutes);
        // EF coi ShowtimeId là bắt buộc nên không so sánh với null được, dù SQL cho phép để trống.
        return db.Orders.Where(order => order.SalesChannel == "POS" && order.Status == "Draft" &&
            order.CreatedAtUtc > earliest && !db.Showtimes.Any(showtime => showtime.ShowtimeId == order.ShowtimeId));
    }
}
