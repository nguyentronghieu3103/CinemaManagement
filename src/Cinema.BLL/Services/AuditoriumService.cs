using System.Data;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class AuditoriumService(AuditoriumRepository rooms, CinemaDbContext db)
{
    public Task<List<ManagerAuditoriumRow>> ListAsync(CancellationToken ct) => rooms.ListAsync(ct);

    public async Task<ManagerSeatMap> SeatMapAsync(int id, CancellationToken ct) =>
        await rooms.SeatMapAsync(id, ct)
        ?? throw BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");

    public async Task<ManagerSeatMap> SaveSeatMapAsync(int id, ManagerSeatMapInput input, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockLayoutAsync(db, id, ct);
        var map = await SeatMapAsync(id, ct);
        var edits = GetEdits(input, map);
        var layout = new ManagerSeatLayout(map);
        foreach (var edit in edits)
        {
            if (layout.Apply(edit) is { } error)
                throw BusinessRuleException.Invalid("invalid_seat_layout", error);
        }

        var before = map.Seats.ToDictionary(seat => (seat.Row, seat.Column));
        var after = layout.Seats.ToDictionary(seat => (seat.Row, seat.Column));
        var changed = before.Keys.Union(after.Keys).Where(position =>
        {
            before.TryGetValue(position, out var previous);
            after.TryGetValue(position, out var next);
            return previous?.SeatType != next?.SeatType || previous?.IsActive != next?.IsActive;
        }).ToArray();

        var physical = (await rooms.TrackedSeatsAsync(id, ct))
            .ToDictionary(seat => ((int)seat.RowNumber, (int)seat.ColumnNumber));
        var protectedIds = changed.Where(position => before.GetValueOrDefault(position)?.SeatType !=
                after.GetValueOrDefault(position)?.SeatType && physical.ContainsKey(position))
            .Select(position => physical[position].SeatId).ToArray();
        var now = DateTime.UtcNow;
        if (protectedIds.Length > 0 && await db.ShowtimeSeats.AnyAsync(seat => seat.AuditoriumId == id &&
            protectedIds.Contains(seat.SeatId) && seat.Showtime.SalesStatus != "Cancelled" &&
            seat.Showtime.RoomBusyUntilUtc > now && (seat.HoldUntilUtc > now ||
                (seat.Ticket != null && seat.Ticket.CancelledAtUtc == null)), ct))
        {
            throw new BusinessRuleException("seat_layout_in_use",
                "Có ghế đang được giữ hoặc đã bán cho suất chưa kết thúc. Không thể gộp, tách hoặc đổi loại ghế đó.");
        }

        foreach (var position in changed)
        {
            after.TryGetValue(position, out var next);
            if (!physical.TryGetValue(position, out var seat))
            {
                if (next is null)
                    continue;
                seat = new Seat
                {
                    AuditoriumId = id,
                    RowNumber = (short)next.Row,
                    ColumnNumber = (short)next.Column,
                    SeatCode = next.Code
                };
                physical.Add(position, seat);
                db.Seats.Add(seat);
            }

            // Giữ bản ghi ghế bị che để bảo toàn mã ghế và các vé cũ tham chiếu tới nó.
            seat.IsActive = next?.IsActive == true;
            if (next is not null)
                seat.SeatType = next.SeatType;
        }

        await db.SaveChangesAsync(ct);
        var changedSeats = changed.Select(position => physical[position]).ToDictionary(seat => seat.SeatId);
        await SyncUpcomingSeatsAsync(id, changedSeats, now, ct);
        await transaction.CommitAsync(ct);
        return await SeatMapAsync(id, ct);
    }

    internal static Task LockLayoutAsync(CinemaDbContext db, int auditoriumId, CancellationToken ct) =>
        PosSeatHoldService.LockResourceAsync(db, $"Cinema.Auditorium.SeatLayout:{auditoriumId}", ct);

    private static IReadOnlyList<ManagerSeatEdit> GetEdits(ManagerSeatMapInput input, ManagerSeatMap map)
    {
        if (input?.Edits is { Count: > 0 } edits && edits.All(edit => edit is not null))
        {
            if (input.OriginalSeats is null || !map.Seats.SequenceEqual(input.OriginalSeats))
                throw new BusinessRuleException("seat_layout_changed", "Sơ đồ ghế vừa thay đổi. Hãy mở lại sơ đồ rồi thử lại.");
            return edits;
        }

        if (input?.Seats is not { Count: > 0 } changes || changes.Any(change => change is null) ||
            changes.Select(change => change.SeatId).Distinct().Count() != changes.Count)
            throw BusinessRuleException.Invalid("invalid_seats", "Danh sách thay đổi ghế trống hoặc không hợp lệ.");

        var byId = map.Seats.ToDictionary(seat => seat.SeatId);
        return changes.Select(change =>
        {
            if (!byId.TryGetValue(change.SeatId, out var seat))
                throw BusinessRuleException.Invalid("seat_not_in_room", "Có ghế không thuộc sơ đồ phòng này.");
            return new ManagerSeatEdit(seat.Row, seat.Column, change.SeatType, change.IsActive);
        }).ToArray();
    }

    private async Task SyncUpcomingSeatsAsync(int auditoriumId, Dictionary<int, Seat> seats, DateTime now,
        CancellationToken ct)
    {
        if (seats.Count == 0)
            return;

        var showtimeIds = await db.Showtimes.Where(showtime => showtime.AuditoriumId == auditoriumId &&
                showtime.SalesStatus != "Cancelled" && showtime.StartsAtUtc > now)
            .Select(showtime => showtime.ShowtimeId).ToArrayAsync(ct);
        var seatIds = seats.Keys.ToArray();
        var existing = (await db.ShowtimeSeats.Where(seat => showtimeIds.Contains(seat.ShowtimeId) &&
                seatIds.Contains(seat.SeatId)).ToListAsync(ct))
            .ToDictionary(seat => (seat.ShowtimeId, seat.SeatId));

        foreach (int showtimeId in showtimeIds)
        {
            foreach (var seat in seats.Values)
            {
                if (existing.TryGetValue((showtimeId, seat.SeatId), out var showtimeSeat))
                {
                    showtimeSeat.SeatType = seat.SeatType;
                    showtimeSeat.IsOpenForSale = seat.IsActive;
                }
                else if (seat.IsActive)
                    db.ShowtimeSeats.Add(new ShowtimeSeat
                    {
                        ShowtimeId = showtimeId,
                        AuditoriumId = auditoriumId,
                        SeatId = seat.SeatId,
                        SeatType = seat.SeatType
                    });
            }
        }
        await db.SaveChangesAsync(ct);
    }
}
