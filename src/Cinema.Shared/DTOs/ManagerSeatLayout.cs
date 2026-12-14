namespace Cinema.Shared.DTOs;

public sealed class ManagerSeatLayout(ManagerSeatMap map)
{
    private readonly Dictionary<(int Row, int Column), ManagerSeat> seats =
        map.Seats.ToDictionary(seat => (seat.Row, seat.Column));

    public IReadOnlyCollection<ManagerSeat> Seats => seats.Values;

    public string? Apply(ManagerSeatEdit edit)
    {
        var position = (edit.Row, edit.Column);
        if (!seats.TryGetValue(position, out var seat))
            return "Vị trí này không có ghế để chỉnh.";
        if (edit.SeatType is not ("Standard" or "VIP" or "Sweetbox"))
            return "Loại ghế chỉ gồm Thường, VIP hoặc Đôi.";

        var right = (edit.Row, edit.Column + 1);
        int span = edit.SeatType == "Sweetbox" ? 2 : 1;
        if (span == 2 && seat.ColumnSpan == 1)
        {
            if (right.Item2 > map.Columns)
                return "Ghế ở cột cuối nên không thể gộp thành ghế đôi.";
            if (seats.TryGetValue(right, out var neighbor) && (neighbor.ColumnSpan != 1 || !neighbor.IsActive))
                return $"Không thể gộp với ghế {neighbor.Code} vì đó là ghế đôi hoặc đang bị khóa.";
            seats.Remove(right);
        }
        else if (span == 1 && seat.ColumnSpan == 2)
        {
            seats.Add(right, new ManagerSeat(0, SeatCode(edit.Row, right.Item2), edit.Row,
                right.Item2, 1, edit.SeatType, edit.IsActive));
        }

        seats[position] = seat with { SeatType = edit.SeatType, IsActive = edit.IsActive, ColumnSpan = span };
        return null;
    }

    public static string RowName(int row)
    {
        string name = string.Empty;
        while (row > 0)
        {
            row--;
            name = (char)('A' + row % 26) + name;
            row /= 26;
        }
        return name;
    }

    public static string SeatCode(int row, int column) => $"{RowName(row)}{column:00}";
}
