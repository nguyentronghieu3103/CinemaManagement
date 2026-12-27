namespace Cinema.Shared.DTOs;

/// <summary>Doanh thu theo ngày thu và ngày thực chi hoàn tiền, tính theo giờ Việt Nam.</summary>
public sealed record ManagerDailyRevenue(DateOnly Date, int Orders, int Tickets, decimal TicketRevenue,
    decimal ConcessionRevenue)
{
    public decimal Total => TicketRevenue + ConcessionRevenue;
}

/// <summary>Doanh thu vé của một phim. Share là tỷ lệ 0..1 trên tổng doanh thu vé cùng kỳ.</summary>
public sealed record ManagerMovieRevenue(int MovieId, string Title, int Tickets, decimal Revenue, double Share);

public sealed record ManagerDashboard(DateTimeOffset GeneratedAt, decimal RevenueToday, decimal RevenueMonth,
    int TicketsToday, int TicketsMonth, int SeatsToday, int SoldSeatsToday, int PendingRefunds,
    IReadOnlyList<ManagerDailyRevenue> Last7Days, IReadOnlyList<ManagerMovieRevenue> TopMovies)
{
    public double OccupancyToday => SeatsToday == 0 ? 0 : (double)SoldSeatsToday / SeatsToday;
}

/// <summary>Tỷ trọng vé bán theo thể loại phim. Share là tỷ lệ 0..1 theo số vé.</summary>
public sealed record ManagerGenreShare(string Genre, int Tickets, decimal Revenue, double Share);

/// <summary>
/// Số liệu tổng hợp theo khoảng ngày (giờ Việt Nam) cho KPI, biểu đồ thể loại và Top phim.
/// Tickets đã trừ RefundedTickets, cùng cách tính với doanh thu.
/// </summary>
public sealed record ManagerReportSummary(DateOnly From, DateOnly To, DateTimeOffset GeneratedAt, int Orders,
    int Tickets, int RefundedTickets, decimal TicketRevenue, decimal ConcessionRevenue, int Seats, int SoldSeats,
    IReadOnlyList<ManagerGenreShare> Genres, IReadOnlyList<ManagerMovieRevenue> TopMovies)
{
    public decimal Total => TicketRevenue + ConcessionRevenue;
    public double Occupancy => Seats == 0 ? 0 : (double)SoldSeats / Seats;
}

public sealed record ManagerRevenueReport(DateOnly From, DateOnly To, DateTimeOffset GeneratedAt,
    IReadOnlyList<ManagerDailyRevenue> Days, IReadOnlyList<ManagerMovieRevenue> Movies)
{
    public int Orders => Days.Sum(day => day.Orders);
    public int Tickets => Days.Sum(day => day.Tickets);
    public decimal TicketRevenue => Days.Sum(day => day.TicketRevenue);
    public decimal ConcessionRevenue => Days.Sum(day => day.ConcessionRevenue);
    public decimal Total => TicketRevenue + ConcessionRevenue;
}
