using Cinema.DAL.Entities;

namespace Cinema.DAL.Repositories;

public static class ShowtimeSeatQueries
{
    public static IQueryable<Seat> WithVisibleLayout(this IQueryable<Seat> seats) =>
        seats.Where(seat => !seat.Auditorium.Seats.Any(left => left.SeatType == "Sweetbox" &&
            left.RowNumber == seat.RowNumber && left.ColumnNumber == seat.ColumnNumber - 1));

    public static IQueryable<ShowtimeSeat> WithVisibleLayout(this IQueryable<ShowtimeSeat> seats) =>
        seats.Where(seat => !seat.Showtime.ShowtimeSeats.Any(left => left.SeatType == "Sweetbox" &&
            left.Seat.RowNumber == seat.Seat.RowNumber &&
            left.Seat.ColumnNumber == seat.Seat.ColumnNumber - 1));
}
