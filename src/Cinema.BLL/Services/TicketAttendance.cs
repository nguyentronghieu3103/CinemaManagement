using Cinema.Shared;

namespace Cinema.BLL.Services;

/// <summary>Tình trạng vào cổng của một đơn vé, dùng chung cho "Vé của tôi" và trang Tra cứu.</summary>
/// <param name="Active">Số vé chưa hủy.</param>
/// <param name="Inside">Số vé chưa hủy đã qua cổng.</param>
/// <param name="ClosedStatus">Trạng thái khi đã hết giờ vào rạp.</param>
internal sealed record TicketAttendance(int Active, int Inside, string? ClosedStatus)
{
    public static TicketAttendance Of<T>(IReadOnlyCollection<T> tickets, Func<T, bool> cancelled, Func<T, bool> checkedIn,
        DateTime startsAtUtc, DateTime endsAtUtc, int? gateClosesAfterMinutes, DateTime nowUtc) =>
        new(tickets.Count(t => !cancelled(t)), tickets.Count(t => !cancelled(t) && checkedIn(t)),
            nowUtc >= endsAtUtc ? "Đã qua giờ chiếu" :
            nowUtc >= GateWindow.ClosesAt(startsAtUtc, endsAtUtc, gateClosesAfterMinutes) ? "Đã hết giờ vào rạp" : null);

    /// <summary>Còn vé chưa vào và cổng chưa đóng.</summary>
    public bool CanStillEnter => Inside < Active && ClosedStatus is null;

    /// <summary>Lời ghi cho khách, hoặc null khi chưa ai vào và suất chưa qua.</summary>
    public string? Status => Active > 0 && Inside == Active ? "Đã vào rạp"
        : Inside > 0 ? $"{Inside}/{Active} vé đã vào" + (ClosedStatus is null ? "" : $" · {ClosedStatus}")
        : ClosedStatus;
}
