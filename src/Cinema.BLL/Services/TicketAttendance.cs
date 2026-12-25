namespace Cinema.BLL.Services;

/// <summary>Tình trạng vào cổng của một đơn vé, dùng chung cho "Vé của tôi" và trang Tra cứu.</summary>
/// <param name="Active">Số vé chưa hủy.</param>
/// <param name="Inside">Số vé chưa hủy đã qua cổng.</param>
/// <param name="IsPast">Cổng của suất đã đóng, vé chưa dùng không vào được nữa.</param>
internal sealed record TicketAttendance(int Active, int Inside, bool IsPast)
{
    public static TicketAttendance Of<T>(IReadOnlyCollection<T> tickets, Func<T, bool> cancelled, Func<T, bool> checkedIn,
        DateTime startsAtUtc, int gateClosesAfterMinutes, DateTime nowUtc) =>
        new(tickets.Count(t => !cancelled(t)), tickets.Count(t => !cancelled(t) && checkedIn(t)),
            GateClosed(startsAtUtc, gateClosesAfterMinutes, nowUtc));

    public static bool GateClosed(DateTime startsAtUtc, int gateClosesAfterMinutes, DateTime nowUtc) =>
        nowUtc >= startsAtUtc.AddMinutes(gateClosesAfterMinutes);

    /// <summary>Còn vé chưa vào và cổng chưa đóng.</summary>
    public bool CanStillEnter => Inside < Active && !IsPast;

    /// <summary>Lời ghi cho khách, hoặc null khi chưa ai vào và suất chưa qua.</summary>
    public string? Status => Active > 0 && Inside == Active ? "Đã vào rạp"
        : Inside > 0 ? $"{Inside}/{Active} vé đã vào" + (IsPast ? " · Đã qua giờ chiếu" : "")
        : IsPast ? "Đã qua giờ chiếu"
        : null;
}
