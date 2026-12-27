using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.DAL.Repositories;

public sealed class AuditoriumRepository(CinemaDbContext db)
{
    private IQueryable<Seat> LayoutSeats => db.Seats.AsNoTracking().WithVisibleLayout();

    public Task<List<ManagerAuditoriumRow>> ListAsync(CancellationToken ct) =>
        Rows(db.Auditoriums.AsNoTracking().OrderBy(room => room.AuditoriumCode)).ToListAsync(ct);

    public Task<ManagerAuditoriumRow> RoomRowAsync(int id, CancellationToken ct) =>
        Rows(db.Auditoriums.AsNoTracking().Where(room => room.AuditoriumId == id)).SingleAsync(ct);

    private IQueryable<ManagerAuditoriumRow> Rows(IQueryable<Auditorium> rooms)
    {
        var seats = LayoutSeats;
        return rooms
            .Select(room => new ManagerAuditoriumRow(
                room.AuditoriumId, room.AuditoriumCode, room.AuditoriumName,
                room.Supports3D ? "3D" : "2D", room.Supports3D, room.RowCount, room.ColumnCount,
                seats.Count(seat => seat.AuditoriumId == room.AuditoriumId),
                seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && seat.IsActive && seat.SeatType == "Standard"),
                seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && seat.IsActive && seat.SeatType == "VIP"),
                seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && seat.IsActive && seat.SeatType == "Sweetbox"),
                seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && !seat.IsActive),
                room.IsActive, db.Showtimes.Any(showtime => showtime.AuditoriumId == room.AuditoriumId)));
    }

    public async Task<ManagerSeatMap?> SeatMapAsync(int auditoriumId, CancellationToken ct)
    {
        var room = await db.Auditoriums.AsNoTracking()
            .Where(item => item.AuditoriumId == auditoriumId)
            .Select(item => new { item.AuditoriumId, item.AuditoriumName, item.Supports3D, item.RowCount, item.ColumnCount })
            .SingleOrDefaultAsync(ct);
        if (room is null)
            return null;

        var seats = await LayoutSeats
            .Where(seat => seat.AuditoriumId == auditoriumId)
            .OrderBy(seat => seat.RowNumber).ThenBy(seat => seat.ColumnNumber)
            .Select(seat => new ManagerSeat(seat.SeatId, seat.SeatCode, seat.RowNumber, seat.ColumnNumber,
                seat.SeatType == "Sweetbox" ? 2 : 1, seat.SeatType, seat.IsActive))
            .ToListAsync(ct);

        return new ManagerSeatMap(room.AuditoriumId, room.AuditoriumName, room.Supports3D ? "3D" : "2D",
            room.RowCount, room.ColumnCount, seats);
    }

    public Task<bool> ExistsAsync(int auditoriumId, CancellationToken ct) =>
        db.Auditoriums.AsNoTracking().AnyAsync(room => room.AuditoriumId == auditoriumId, ct);

    public Task<List<Seat>> TrackedSeatsAsync(int auditoriumId, CancellationToken ct) =>
        db.Seats.Where(seat => seat.AuditoriumId == auditoriumId).ToListAsync(ct);

}
