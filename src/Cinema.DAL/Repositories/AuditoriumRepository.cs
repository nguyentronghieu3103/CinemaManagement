using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Cinema.DAL.Repositories;

public sealed class AuditoriumRepository(CinemaDbContext db)
{
    public Task<List<ManagerAuditoriumRow>> ListAsync(CancellationToken ct) =>
        db.Auditoriums.AsNoTracking()
            .OrderBy(room => room.AuditoriumCode)
            .Select(room => new ManagerAuditoriumRow(
                room.AuditoriumId, room.AuditoriumCode, room.AuditoriumName,
                room.Supports3D ? "3D" : "2D", room.Supports3D, room.RowCount, room.ColumnCount,
                db.Seats.Count(seat => seat.AuditoriumId == room.AuditoriumId),
                db.Seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && seat.IsActive && seat.SeatType == "Standard"),
                db.Seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && seat.IsActive && seat.SeatType == "VIP"),
                db.Seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && seat.IsActive && seat.SeatType == "Sweetbox"),
                db.Seats.Count(seat => seat.AuditoriumId == room.AuditoriumId && !seat.IsActive),
                room.IsActive))
            .ToListAsync(ct);

    public async Task<ManagerSeatMap?> SeatMapAsync(int auditoriumId, CancellationToken ct)
    {
        var room = await db.Auditoriums.AsNoTracking()
            .Where(item => item.AuditoriumId == auditoriumId)
            .Select(item => new { item.AuditoriumId, item.AuditoriumName, item.Supports3D, item.RowCount, item.ColumnCount })
            .SingleOrDefaultAsync(ct);
        if (room is null)
            return null;

        var seats = await db.Seats.AsNoTracking()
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

    /// <summary>
    /// Đổi loại ghế trên các suất chưa chiếu, chưa hủy, ghế chưa bán và không đang được giữ,
    /// để giá POS theo đúng sơ đồ mới. Vé đã bán giữ nguyên loại ghế lúc bán.
    /// </summary>
    public Task<int> RetypeUpcomingShowtimeSeatsAsync(int auditoriumId, IReadOnlyCollection<int> seatIds,
        string seatType, DateTime nowUtc, CancellationToken ct) =>
        db.ShowtimeSeats
            .Where(item => item.AuditoriumId == auditoriumId && seatIds.Contains(item.SeatId) &&
                           item.SeatType != seatType && item.HeldByOrderId == null &&
                           db.Showtimes.Any(showtime => showtime.ShowtimeId == item.ShowtimeId &&
                               showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > nowUtc) &&
                           !db.Tickets.Any(ticket => ticket.ShowtimeId == item.ShowtimeId &&
                               ticket.SeatId == item.SeatId && ticket.CancelledAtUtc == null))
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.SeatType, seatType), ct);

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct) =>
        db.Database.BeginTransactionAsync(ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
