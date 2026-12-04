using Cinema.DAL.Data;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

internal static class PosTicketPricing
{
    internal static async Task<Dictionary<string, decimal>> GetAsync(CinemaDbContext db, int showtimeId,
        string format, DateTime startsAtUtc, CancellationToken ct)
    {
        var localStart = new DateTimeOffset(startsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
        var date = DateOnly.FromDateTime(localStart.DateTime);
        var time = TimeOnly.FromDateTime(localStart.DateTime);
        bool weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        var rules = await db.TicketPriceRules.AsNoTracking().Where(rule =>
            rule.IsActive && (rule.ShowtimeId == null || rule.ShowtimeId == showtimeId) &&
            (rule.FormatCode == null || rule.FormatCode == format) &&
            (rule.EffectiveFromDate == null || rule.EffectiveFromDate <= date) &&
            (rule.EffectiveToDate == null || rule.EffectiveToDate >= date)).ToListAsync(ct);

        var applicable = rules.Where(rule =>
            (rule.DayType is "Any" or "Holiday" || rule.DayType == (weekend ? "Weekend" : "Weekday")) &&
            (rule.AppliesFromLocal is not { } from || rule.AppliesToLocal is not { } to ||
                (from < to ? time >= from && time < to : time >= from || time < to))).ToArray();

        var prices = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (string seatType in new[] { "Standard", "VIP", "Sweetbox" })
        {
            var matching = applicable.Where(rule => rule.SeatType == null || rule.SeatType == seatType).ToArray();
            var baseRule = matching.Where(rule => rule.RuleType == "Base")
                .OrderByDescending(rule => rule.ShowtimeId != null)
                .ThenByDescending(rule => rule.Priority)
                .ThenByDescending(rule => rule.SeatType != null)
                .ThenByDescending(rule => rule.FormatCode != null)
                .ThenByDescending(rule => rule.DayType == "Holiday")
                .ThenByDescending(rule => rule.DayType != "Any")
                .ThenBy(rule => rule.TicketPriceRuleId)
                .FirstOrDefault();
            if (baseRule is not null)
                prices.Add(seatType, baseRule.Amount + matching.Where(rule => rule.RuleType == "Surcharge").Sum(rule => rule.Amount));
        }

        return prices;
    }
}
