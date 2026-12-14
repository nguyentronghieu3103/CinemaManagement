using Cinema.DAL.Entities;
using Cinema.DAL.Repositories;
using Cinema.Shared.DTOs;

namespace Cinema.BLL.Services;

public sealed class AuditoriumService(AuditoriumRepository rooms)
{
    private static readonly string[] SeatTypes = { "Standard", "VIP", "Sweetbox" };

    public Task<List<ManagerAuditoriumRow>> ListAsync(CancellationToken ct) => rooms.ListAsync(ct);

    public async Task<ManagerSeatMap> SeatMapAsync(int id, CancellationToken ct) =>
        await rooms.SeatMapAsync(id, ct)
        ?? throw BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");

    /// <summary>
    /// Lưu loại ghế và trạng thái hỏng/khóa. Ghế đôi chiếm 2 ô: đổi ghế đơn thành ghế đôi cần ô bên phải trống,
    /// đổi ghế đôi thành ghế đơn thì ô bên phải được để trống. Ghế khóa bị POS chặn bán ngay, kể cả suất đã lên lịch.
    /// </summary>
    public async Task<ManagerSeatMap> SaveSeatMapAsync(int id, ManagerSeatMapInput input, CancellationToken ct)
    {
        if (input?.Seats is not { Count: > 0 } changes || changes.Any(change => change is null))
            throw BusinessRuleException.Invalid("invalid_seats", "Chưa có thay đổi ghế nào.");
        if (changes.Select(change => change.SeatId).Distinct().Count() != changes.Count)
            throw BusinessRuleException.Invalid("invalid_seats", "Danh sách ghế bị trùng.");
        if (changes.Any(change => !SeatTypes.Contains(change.SeatType)))
            throw BusinessRuleException.Invalid("invalid_seat_type", "Loại ghế chỉ gồm Thường, VIP hoặc Đôi.");
        var map = await rooms.SeatMapAsync(id, ct)
                  ?? throw BusinessRuleException.NotFound("room_not_found", "Không tìm thấy phòng chiếu.");

        var seats = (await rooms.TrackedSeatsAsync(id, ct)).ToDictionary(seat => seat.SeatId);
        var finalTypes = seats.Values.ToDictionary(seat => seat.SeatId, seat => seat.SeatType);
        foreach (var change in changes)
        {
            if (!seats.ContainsKey(change.SeatId))
                throw BusinessRuleException.Invalid("seat_not_in_room", "Có ghế không thuộc phòng này.");
            finalTypes[change.SeatId] = change.SeatType;
        }
        ValidateLayout(seats.Values, finalTypes, map.Columns);
        var retyped = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        foreach (var change in changes)
        {
            if (!seats.TryGetValue(change.SeatId, out var seat))
                throw BusinessRuleException.Invalid("seat_not_in_room", "Có ghế không thuộc phòng này.");

            if (seat.SeatType != change.SeatType)
            {
                seat.SeatType = change.SeatType;
                if (!retyped.TryGetValue(change.SeatType, out var ids))
                    retyped[change.SeatType] = ids = new List<int>();
                ids.Add(seat.SeatId);
            }

            seat.IsActive = change.IsActive;
        }

        DateTime now = DateTime.UtcNow;
        await using (var transaction = await rooms.BeginTransactionAsync(ct))
        {
            await rooms.SaveAsync(ct);
            foreach (var (seatType, ids) in retyped)
                await rooms.RetypeUpcomingShowtimeSeatsAsync(id, ids, seatType, now, ct);
            await transaction.CommitAsync(ct);
        }

        return await SeatMapAsync(id, ct);
    }

    /// <summary>Không ghế nào được chồng lên nhau hoặc tràn ra ngoài số cột của phòng (ghế đôi chiếm 2 ô).</summary>
    private static void ValidateLayout(IEnumerable<Seat> seats, IReadOnlyDictionary<int, string> types, int columns)
    {
        foreach (var row in seats.GroupBy(seat => seat.RowNumber))
        {
            var owners = new Dictionary<int, Seat>();
            foreach (var seat in row.OrderBy(seat => seat.ColumnNumber))
            {
                int span = types[seat.SeatId] == "Sweetbox" ? 2 : 1;
                if (seat.ColumnNumber + span - 1 > columns)
                    throw BusinessRuleException.Invalid("sweetbox_layout",
                        $"Ghế {seat.SeatCode} ở cột cuối nên không đổi thành ghế đôi được (ghế đôi cần 2 ô).");
                for (int column = seat.ColumnNumber; column < seat.ColumnNumber + span; column++)
                    if (!owners.TryAdd(column, seat))
                        throw BusinessRuleException.Invalid("sweetbox_layout",
                            $"Ghế {owners[column].SeatCode} và {seat.SeatCode} sẽ chồng lên nhau. Ghế đôi cần ô bên phải trống.");
            }
        }
    }
}
