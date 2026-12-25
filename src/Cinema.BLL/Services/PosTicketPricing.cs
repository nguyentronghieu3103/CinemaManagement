using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

internal static class PosTicketPricing
{
    internal static async Task<Dictionary<string, decimal>> GetAsync(CinemaDbContext db, int showtimeId,
        string format, DateTime startsAtUtc, CancellationToken ct)
    {
        var rules = await db.TicketPriceRules.AsNoTracking().Where(rule =>
            rule.IsActive && (rule.ShowtimeId == null || rule.ShowtimeId == showtimeId)).ToListAsync(ct);
        return Calculate(rules, format, startsAtUtc);
    }

    internal static bool IsWeekend(DayOfWeek day) => day is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>Giá theo loại ghế. <paramref name="rules"/> là các quy tắc đang bật, dùng chung hoặc riêng của suất này.</summary>
    internal static Dictionary<string, decimal> Calculate(IEnumerable<TicketPriceRule> rules, string format, DateTime startsAtUtc)
    {
        var localStart = new DateTimeOffset(startsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
        var date = DateOnly.FromDateTime(localStart.DateTime);
        var time = TimeOnly.FromDateTime(localStart.DateTime);
        bool weekend = IsWeekend(date.DayOfWeek);
        var applicable = rules.Where(rule =>
            (rule.FormatCode == null || rule.FormatCode == format) &&
            (rule.EffectiveFromDate == null || rule.EffectiveFromDate <= date) &&
            (rule.EffectiveToDate == null || rule.EffectiveToDate >= date) &&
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
