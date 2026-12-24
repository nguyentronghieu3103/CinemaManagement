using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

public sealed class ReportService(ReportRepository reports)
{
    private const int MaxReportDays = 366;

    public async Task<ManagerDashboard> DashboardAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset);
        var today = DateOnly.FromDateTime(now.DateTime);
        var weekStart = today.AddDays(-6);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var from = weekStart < monthStart ? weekStart : monthStart;

        var orders = await reports.PaidOrdersAsync(ToUtc(from), ToUtc(today.AddDays(1)), ct);
        var todayOrders = orders.Where(order => LocalDate(order.OccurredAtUtc) == today).ToList();
        var monthOrders = orders.Where(order => LocalDate(order.OccurredAtUtc) >= monthStart).ToList();

        var movies = Rank(MovieRevenue(monthOrders), 5);
        var (seats, sold) = await reports.OccupancyAsync(ToUtc(today), ToUtc(today.AddDays(1)), ct);
        int pending = await reports.PendingRefundsAsync(ct);

        return new ManagerDashboard(now,
            todayOrders.Sum(order => order.Total), monthOrders.Sum(order => order.Total),
            todayOrders.Sum(order => order.Tickets), monthOrders.Sum(order => order.Tickets),
            seats, sold, pending, Daily(orders, weekStart, today), movies);
    }

    /// <summary>KPI, tỷ trọng thể loại và Top 5 phim trong khoảng ngày [from, to] theo giờ Việt Nam.</summary>
    public async Task<ManagerReportSummary> SummaryAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        ValidateRange(from, to);
        DateTime fromUtc = ToUtc(from), toUtc = ToUtc(to.AddDays(1));

        var orders = await reports.PaidOrdersAsync(fromUtc, toUtc, ct);
        var movies = MovieRevenue(orders);
        var genres = orders.Where(fact => fact.Genre != null && (fact.Tickets != 0 || fact.Total != fact.Concessions))
            .GroupBy(fact => fact.Genre!)
            .Select(group => new GenreTicketFact(group.Key, group.Sum(fact => fact.Tickets),
                group.Sum(fact => fact.Total - fact.Concessions))).ToList();
        var (seats, sold) = await reports.OccupancyAsync(fromUtc, toUtc, ct);

        decimal total = orders.Sum(order => order.Total);
        decimal concessions = orders.Sum(order => order.Concessions);
        int refundedTickets = -orders.Where(order => order.IsRefund).Sum(order => order.Tickets);
        // Thể loại chỉ có vé hoàn trong kỳ thì số vé âm, không tính vào tỷ trọng.
        int genreTickets = genres.Sum(genre => Math.Max(0, genre.Tickets));
        var genreShares = genres
            .OrderByDescending(genre => genre.Tickets).ThenByDescending(genre => genre.Revenue).ThenBy(genre => genre.Genre)
            .Select(genre => new ManagerGenreShare(genre.Genre, genre.Tickets, genre.Revenue,
                genreTickets == 0 ? 0 : (double)Math.Max(0, genre.Tickets) / genreTickets))
            .ToList();

        return new ManagerReportSummary(from, to, DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset),
            orders.Count(order => !order.IsRefund), orders.Sum(order => order.Tickets), refundedTickets,
            total - concessions, concessions, seats, sold,
            genreShares, Rank(movies, 5));
    }

    public async Task<ManagerRevenueReport> RevenueAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        ValidateRange(from, to);

        var orders = await reports.PaidOrdersAsync(ToUtc(from), ToUtc(to.AddDays(1)), ct);
        var movies = Rank(MovieRevenue(orders), int.MaxValue);
        return new ManagerRevenueReport(from, to, DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset),
            Daily(orders, from, to), movies);
    }

    private static void ValidateRange(DateOnly from, DateOnly to)
    {
        if (from == DateOnly.MinValue || to == DateOnly.MaxValue)
            throw BusinessRuleException.Invalid("invalid_range", "Khoảng ngày nằm ngoài giới hạn hỗ trợ.");
        if (to < from)
            throw BusinessRuleException.Invalid("invalid_range", "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");
        if (to.DayNumber - from.DayNumber + 1 > MaxReportDays)
            throw BusinessRuleException.Invalid("range_too_long", "Mỗi báo cáo tối đa 366 ngày.");
    }

    private static List<ManagerDailyRevenue> Daily(IEnumerable<PaidOrderFact> orders, DateOnly from, DateOnly to)
    {
        var byDate = orders.GroupBy(order => LocalDate(order.OccurredAtUtc)).ToDictionary(group => group.Key);
        var days = new List<ManagerDailyRevenue>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (byDate.TryGetValue(date, out var group))
            {
                decimal concessions = group.Sum(order => order.Concessions);
                days.Add(new ManagerDailyRevenue(date, group.Count(order => !order.IsRefund), group.Sum(order => order.Tickets),
                    group.Sum(order => order.Total) - concessions, concessions));
            }
            else
            {
                days.Add(new ManagerDailyRevenue(date, 0, 0, 0, 0));
            }
        }

        return days;
    }

    private static List<MovieTicketFact> MovieRevenue(IEnumerable<PaidOrderFact> orders) => orders
        .Where(fact => fact.MovieId != null && (fact.Tickets != 0 || fact.Total != fact.Concessions))
        .GroupBy(fact => new { Id = fact.MovieId!.Value, Title = fact.MovieTitle! })
        .Select(group => new MovieTicketFact(group.Key.Id, group.Key.Title, group.Sum(fact => fact.Tickets),
            group.Sum(fact => fact.Total - fact.Concessions))).ToList();

    private static List<ManagerMovieRevenue> Rank(IReadOnlyCollection<MovieTicketFact> facts, int take)
    {
        decimal total = facts.Sum(item => Math.Max(0, item.Revenue));
        return facts.OrderByDescending(item => item.Revenue).ThenByDescending(item => item.Tickets)
            .ThenBy(item => item.Title).Take(take)
            .Select(item => new ManagerMovieRevenue(item.MovieId, item.Title, item.Tickets, item.Revenue,
                total == 0 ? 0 : (double)(Math.Max(0, item.Revenue) / total)))
            .ToList();
    }

    internal static DateTime ToUtc(DateOnly localDate) =>
        new DateTimeOffset(localDate.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset).UtcDateTime;

    internal static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(utc.Add(CinemaLocalTime.Offset));
}
