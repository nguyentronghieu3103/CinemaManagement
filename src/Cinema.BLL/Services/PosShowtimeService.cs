using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class PosShowtimeService(CinemaDbContext db)
{
    public async Task<IReadOnlyList<PosMovieShowtimes>> GetShowtimesAsync(DateOnly date, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var startOfDay = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), CinemaLocalTime.Offset);
        DateTime from = startOfDay.UtcDateTime;
        DateTime until = startOfDay.AddDays(1).UtcDateTime;
        var seatStates = SeatStates(now);
        var roomSeats = db.Seats.WithVisibleLayout();

        var showtimes = await OnSaleShowtimes(now)
            .Where(showtime => showtime.StartsAtUtc >= from && showtime.StartsAtUtc < until)
            .OrderBy(showtime => showtime.Movie.Title)
            .ThenBy(showtime => showtime.StartsAtUtc)
            .ThenBy(showtime => showtime.ShowtimeId)
            .Select(showtime => new
            {
                showtime.MovieId,
                showtime.Movie.Title,
                showtime.Movie.Genre,
                showtime.Movie.DurationMinutes,
                showtime.Movie.AgeRating,
                showtime.Movie.PosterUrl,
                showtime.ShowtimeId,
                showtime.StartsAtUtc,
                showtime.Auditorium.AuditoriumName,
                showtime.FormatCode,
                SeatsRemaining = seatStates.Count(seat => seat.ShowtimeId == showtime.ShowtimeId &&
                    seat.Availability == PosSeatAvailability.Available),
                TotalSeats = roomSeats.Count(seat => seat.AuditoriumId == showtime.AuditoriumId)
            })
            .ToListAsync(ct);

        return showtimes
            .GroupBy(showtime => new
            {
                showtime.MovieId, showtime.Title, showtime.Genre, showtime.DurationMinutes, showtime.AgeRating,
                showtime.PosterUrl
            })
            .Select(movie => new PosMovieShowtimes(
                movie.Key.MovieId, movie.Key.Title, movie.Key.Genre, movie.Key.DurationMinutes, movie.Key.AgeRating,
                movie.Select(showtime => new PosShowtimeSummary(
                    showtime.ShowtimeId,
                    new DateTimeOffset(showtime.StartsAtUtc, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset),
                    showtime.AuditoriumName, showtime.FormatCode, showtime.SeatsRemaining, showtime.TotalSeats))
                    .ToArray(), movie.Key.PosterUrl))
            .ToArray();
    }

    public async Task<PosShowtimeSeatMap?> GetSeatMapAsync(int showtimeId, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        var seatStates = SeatStates(now);
        var roomSeats = db.Seats.WithVisibleLayout();

        var showing = await OnSaleShowtimes(now)
            .Where(showtime => showtime.ShowtimeId == showtimeId)
            .Select(showtime => new
            {
                showtime.FormatCode,
                showtime.StartsAtUtc,
                showtime.Auditorium.RowCount,
                showtime.Auditorium.ColumnCount,
                showtime.Auditorium.AuditoriumName,
                ScreenType = showtime.Auditorium.Supports3D ? "3D" : "2D",
                Seats = seatStates.Where(seat => seat.ShowtimeId == showtime.ShowtimeId)
                    .OrderBy(seat => seat.Row)
                    .ThenBy(seat => seat.Column)
                    .Select(seat => new PosShowtimeSeat(seat.SeatId, seat.Code, seat.Row, seat.Column,
                        seat.SeatType, seat.Availability, null, seat.SeatType == "Sweetbox" ? 2 : 1))
                    .ToList(),
                MissingSeats = roomSeats.Where(seat => seat.AuditoriumId == showtime.AuditoriumId &&
                        !showtime.ShowtimeSeats.Any(snapshot => snapshot.SeatId == seat.SeatId ||
                            (snapshot.SeatType == "Sweetbox" && snapshot.Seat.RowNumber == seat.RowNumber &&
                                snapshot.Seat.ColumnNumber == seat.ColumnNumber - 1)))
                    .Select(seat => new PosShowtimeSeat(seat.SeatId, seat.SeatCode, seat.RowNumber, seat.ColumnNumber,
                        seat.SeatType, PosSeatAvailability.Blocked, null, seat.SeatType == "Sweetbox" ? 2 : 1))
                    .ToList()
            })
            .SingleOrDefaultAsync(ct);

        if (showing is null)
            return null;

        var prices = await PosTicketPricing.GetAsync(db, showtimeId, showing.FormatCode, showing.StartsAtUtc, ct);
        var seats = showing.Seats.Concat(showing.MissingSeats)
            .OrderBy(seat => seat.Row).ThenBy(seat => seat.Column)
            .Select(seat => seat with { Price = prices.TryGetValue(seat.SeatType, out decimal price) ? price : null })
            .ToArray();
        return new PosShowtimeSeatMap(showtimeId, showing.RowCount, showing.ColumnCount, seats,
            showing.ScreenType, showing.AuditoriumName);
    }

    public async Task<PosHoldResult> ValidateSelectionAsync(int showtimeId, IReadOnlyList<PosSeatChoice>? seats,
        CancellationToken ct)
    {
        if (seats is not { Count: > 0 } || seats.Any(seat => seat is null || seat.SeatId <= 0) ||
            seats.Select(seat => seat.SeatId).Distinct().Count() != seats.Count)
            return new(PosHoldFailure.InvalidSelection);

        var map = await GetSeatMapAsync(showtimeId, ct);
        if (map is null)
            return new(PosHoldFailure.ShowtimeClosed);

        var byId = map.Seats.ToDictionary(seat => seat.SeatId);
        if (seats.Any(choice => choice.ExpectedSeatType is { } type &&
            byId.TryGetValue(choice.SeatId, out var seat) && type != seat.SeatType))
            return new(PosHoldFailure.SeatLayoutChanged);
        var unavailable = seats.Where(choice => !byId.TryGetValue(choice.SeatId, out var seat) ||
            seat.Availability != PosSeatAvailability.Available).Select(choice => choice.SeatId).ToArray();
        if (unavailable.Length > 0)
            return new(PosHoldFailure.SeatsUnavailable, SeatIds: unavailable);

        var gaps = PosSeatSelectionRules.FindGaps(map.Seats, seats.Select(seat => seat.SeatId).ToHashSet());
        if (gaps.Count > 0)
            return new(PosHoldFailure.SeatGap, SeatIds: gaps.Select(seat => seat.SeatId).ToArray());

        if (seats.Any(choice => byId[choice.SeatId].Price is null))
            return new(PosHoldFailure.PriceMissing);

        return new(seats.Any(choice => byId[choice.SeatId].Price != choice.ExpectedPrice)
            ? PosHoldFailure.PriceChanged : PosHoldFailure.None);
    }

    private IQueryable<Showtime> OnSaleShowtimes(DateTime now) => db.Showtimes.AsNoTracking()
        .Where(showtime => showtime.SalesStatus == "OnSale" && showtime.StartsAtUtc > now && showtime.Auditorium.IsActive);

    private IQueryable<SeatState> SeatStates(DateTime now) => db.ShowtimeSeats.AsNoTracking().WithVisibleLayout()
        .Select(seat => new SeatState
        {
            ShowtimeId = seat.ShowtimeId,
            SeatId = seat.SeatId,
            Code = seat.Seat.SeatCode,
            Row = seat.Seat.RowNumber,
            Column = seat.Seat.ColumnNumber,
            SeatType = seat.SeatType,
            Availability = db.Tickets.Any(ticket => ticket.ShowtimeId == seat.ShowtimeId &&
                ticket.SeatId == seat.SeatId && ticket.CancelledAtUtc == null)
                ? PosSeatAvailability.Sold
                : seat.IsBlocked || !seat.Seat.IsActive ? PosSeatAvailability.Blocked
                : seat.HoldUntilUtc > now ? PosSeatAvailability.Held
                : PosSeatAvailability.Available
        });

    private sealed class SeatState
    {
        public int ShowtimeId { get; init; }
        public int SeatId { get; init; }
        public string Code { get; init; } = string.Empty;
        public int Row { get; init; }
        public int Column { get; init; }
        public string SeatType { get; init; } = string.Empty;
        public PosSeatAvailability Availability { get; init; }
    }
}
