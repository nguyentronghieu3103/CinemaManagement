using Cinema.Shared.DTOs;

namespace Cinema.Shared;

public static class PosSeatSelectionRules
{
    public static IReadOnlyList<PosShowtimeSeat> FindGaps(IReadOnlyList<PosShowtimeSeat> seats, IReadOnlySet<int> selectedIds)
    {
        var gaps = new List<PosShowtimeSeat>();
        foreach (var row in seats.GroupBy(seat => seat.Row))
        {
            var pending = new List<PosShowtimeSeat>();
            int nextColumn = 0;
            bool afterSelected = false;
            foreach (var seat in row.OrderBy(seat => seat.Column))
            {
                if (seat.Column != nextColumn)
                {
                    pending.Clear();
                    afterSelected = false;
                }

                nextColumn = seat.Column + (seat.SeatType == "Sweetbox" ? 2 : 1);
                if (selectedIds.Contains(seat.SeatId))
                {
                    gaps.AddRange(pending);
                    pending.Clear();
                    afterSelected = true;
                }
                else if (afterSelected && seat.Availability == PosSeatAvailability.Available)
                {
                    pending.Add(seat);
                }
            }
        }

        return gaps;
    }
}
