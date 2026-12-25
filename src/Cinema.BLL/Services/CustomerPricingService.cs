using Cinema.DAL.Data;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Khoảng giá của một loại ghế, gộp từ các suất đang mở bán.</summary>
public sealed record CustomerTicketPriceDto(string Format, string SeatType, bool IsWeekend, decimal From, decimal To);

public sealed class CustomerPricingService(CinemaDbContext db)
{
    /// <summary>Bảng giá lấy từ giá thật của các suất đang mở bán, nên Quản lý đổi giá suất nào thì bảng đổi theo.</summary>
    public async Task<CustomerTicketPriceDto[]> TicketPricesAsync(CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var onSale = db.Showtimes.AsNoTracking().Where(s => s.SalesStatus == "OnSale" && s.StartsAtUtc > now && s.Auditorium.IsActive);
        var showtimes = await onSale.Select(s => new { s.ShowtimeId, s.AuditoriumId, s.FormatCode, s.StartsAtUtc }).ToListAsync(ct);
        var rules = await db.TicketPriceRules.AsNoTracking().Where(rule => rule.IsActive &&
            (rule.ShowtimeId == null || onSale.Any(s => s.ShowtimeId == rule.ShowtimeId))).ToListAsync(ct);
        var shared = rules.Where(rule => rule.ShowtimeId == null).ToArray();
        var own = rules.Where(rule => rule.ShowtimeId != null).ToLookup(rule => rule.ShowtimeId!.Value);
        var seatTypes = (await db.Seats.AsNoTracking().Where(seat => seat.IsActive)
            .Select(seat => new { seat.AuditoriumId, seat.SeatType }).Distinct().ToListAsync(ct)).ToLookup(s => s.AuditoriumId, s => s.SeatType);

        return showtimes.SelectMany(s =>
            {
                var day = new DateTimeOffset(s.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset).DayOfWeek;
                return PosTicketPricing.Calculate(shared.Concat(own[s.ShowtimeId]), s.FormatCode, s.StartsAtUtc)
                    .Where(price => seatTypes[s.AuditoriumId].Contains(price.Key))
                    .Select(price => (s.FormatCode, SeatType: price.Key, IsWeekend: PosTicketPricing.IsWeekend(day), Price: price.Value));
            })
            .GroupBy(row => (row.FormatCode, row.SeatType, row.IsWeekend))
            .Select(group => new CustomerTicketPriceDto(group.Key.FormatCode, group.Key.SeatType, group.Key.IsWeekend,
                group.Min(row => row.Price), group.Max(row => row.Price)))
            .OrderBy(row => row.Format).ThenBy(row => row.From).ToArray();
    }
}
