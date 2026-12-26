using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cinema.DAL.Repositories;

public sealed record ShowtimeFact(int Id, int AuditoriumId, string Auditorium, int MovieId, string Movie,
    string Format, DateTime StartsAtUtc, DateTime EndsAtUtc, DateTime BusyUntilUtc, string SalesStatus,
    int SoldTickets, int TotalSeats);

public sealed record ShowtimeConflict(int Id, string Movie, DateTime StartsAtUtc, DateTime BusyUntilUtc);

public sealed class ShowtimeRepository(CinemaDbContext db)
{
    public Task<List<ShowtimeFact>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        Facts(db.Showtimes.AsNoTracking().Where(showtime =>
                showtime.StartsAtUtc >= fromUtc && showtime.StartsAtUtc < toUtc))
            .ToListAsync(ct);

    public Task<ShowtimeFact?> FactAsync(int id, CancellationToken ct) =>
        Facts(db.Showtimes.AsNoTracking().Where(showtime => showtime.ShowtimeId == id)).SingleOrDefaultAsync(ct);

    /// <summary>Các quy tắc giá đang hiệu lực gắn riêng cho những suất được chọn.</summary>
    public Task<List<TicketPriceRule>> ShowtimeRulesAsync(IReadOnlyCollection<int> showtimeIds, CancellationToken ct) =>
        db.TicketPriceRules.AsNoTracking()
            .Where(rule => rule.IsActive && rule.ShowtimeId != null && showtimeIds.Contains(rule.ShowtimeId.Value))
            .ToListAsync(ct);

    public Task<List<Movie>> SchedulableMoviesAsync(DateOnly today, CancellationToken ct) =>
        db.Movies.AsNoTracking()
            .Where(movie => movie.LicenseStatus == "Approved" && movie.ReleaseStatus != "Stopped" &&
                (movie.LicenseEndDate == null || movie.LicenseEndDate >= today))
            .OrderBy(movie => movie.Title)
            .ToListAsync(ct);

    public Task<List<Auditorium>> ActiveRoomsAsync(CancellationToken ct) =>
        db.Auditoriums.AsNoTracking().Where(room => room.IsActive).OrderBy(room => room.AuditoriumCode).ToListAsync(ct);

    public Task<Movie?> MovieAsync(int id, CancellationToken ct) =>
        db.Movies.AsNoTracking().SingleOrDefaultAsync(movie => movie.MovieId == id, ct);

    public Task<Auditorium?> RoomAsync(int id, CancellationToken ct) =>
        db.Auditoriums.AsNoTracking().SingleOrDefaultAsync(room => room.AuditoriumId == id, ct);

    public Task<Showtime?> TrackedAsync(int id, CancellationToken ct) =>
        db.Showtimes.SingleOrDefaultAsync(showtime => showtime.ShowtimeId == id, ct);

    /// <summary>Suất còn hiệu lực cùng phòng có khoảng [bắt đầu, hết dọn phòng) giao nhau với khoảng mới.</summary>
    public Task<ShowtimeConflict?> FindOverlapAsync(int auditoriumId, DateTime startsAtUtc, DateTime busyUntilUtc,
        int? excludeShowtimeId, CancellationToken ct) =>
        db.Showtimes.AsNoTracking()
            .Where(showtime => showtime.AuditoriumId == auditoriumId && showtime.SalesStatus != "Cancelled" &&
                               showtime.ShowtimeId != excludeShowtimeId &&
                               showtime.StartsAtUtc < busyUntilUtc && startsAtUtc < showtime.RoomBusyUntilUtc)
            .OrderBy(showtime => showtime.StartsAtUtc)
            .Select(showtime => new ShowtimeConflict(showtime.ShowtimeId, showtime.Movie.Title,
                showtime.StartsAtUtc, showtime.RoomBusyUntilUtc))
            .FirstOrDefaultAsync(ct);

    public Task<List<Seat>> LayoutSeatsAsync(int auditoriumId, CancellationToken ct) =>
        db.Seats.AsNoTracking().WithVisibleLayout().Where(seat => seat.AuditoriumId == auditoriumId).ToListAsync(ct);

    public Task<List<string>> SeatTypesAsync(int showtimeId, CancellationToken ct) =>
        db.ShowtimeSeats.AsNoTracking().WithVisibleLayout().Where(seat => seat.ShowtimeId == showtimeId && seat.Seat.IsActive)
            .Select(seat => seat.SeatType).Distinct().ToListAsync(ct);

    public Task<bool> HasActiveTicketsAsync(int showtimeId, CancellationToken ct) =>
        db.Tickets.AsNoTracking().AnyAsync(ticket => ticket.ShowtimeId == showtimeId && ticket.CancelledAtUtc == null, ct);

    public Task<bool> HasActiveHoldsAsync(int showtimeId, DateTime nowUtc, CancellationToken ct) =>
        db.ShowtimeSeats.AsNoTracking().AnyAsync(seat => seat.ShowtimeId == showtimeId &&
            seat.HeldByOrderId != null && seat.HoldUntilUtc > nowUtc, ct);

    public void Add(Showtime showtime) => db.Showtimes.Add(showtime);

    public void AddSeats(IEnumerable<ShowtimeSeat> seats) => db.ShowtimeSeats.AddRange(seats);

    public async Task ReplaceShowtimeRulesAsync(int showtimeId, IEnumerable<TicketPriceRule> rules, bool keepSurcharges,
        CancellationToken ct)
    {
        var current = await db.TicketPriceRules
            .Where(rule => rule.ShowtimeId == showtimeId && rule.IsActive && (!keepSurcharges || rule.RuleType != "Surcharge"))
            .ToListAsync(ct);
        foreach (var rule in current)
            rule.IsActive = false;
        db.TicketPriceRules.AddRange(rules);
        await db.SaveChangesAsync(ct);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct) =>
        db.Database.BeginTransactionAsync(ct);

    public Task<int> RenameSurchargeAsync(int ruleId, string name, CancellationToken ct) =>
        db.TicketPriceRules.Where(rule => rule.TicketPriceRuleId == ruleId && rule.IsActive)
            .ExecuteUpdateAsync(update => update.SetProperty(rule => rule.RuleName, name), ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private IQueryable<ShowtimeFact> Facts(IQueryable<Showtime> query)
    {
        var seats = db.ShowtimeSeats.WithVisibleLayout();
        return query.OrderBy(showtime => showtime.Auditorium.AuditoriumCode)
            .ThenBy(showtime => showtime.StartsAtUtc)
            .Select(showtime => new ShowtimeFact(
                showtime.ShowtimeId, showtime.AuditoriumId, showtime.Auditorium.AuditoriumName,
                showtime.MovieId, showtime.Movie.Title, showtime.FormatCode,
                showtime.StartsAtUtc, showtime.EndsAtUtc, showtime.RoomBusyUntilUtc, showtime.SalesStatus,
                db.Tickets.Count(ticket => ticket.ShowtimeId == showtime.ShowtimeId && ticket.CancelledAtUtc == null),
                seats.Count(seat => seat.ShowtimeId == showtime.ShowtimeId)));
    }
}
