namespace Cinema.Shared;

/// <summary>Thời gian cổng soát vé mở quanh giờ chiếu. Máy chủ và màn hình Chính sách rạp dùng chung quy tắc này.</summary>
public static class GateWindow
{
    public const int MinimumMinutes = 10;

    public static DateTime ClosesAt(DateTime startsAt, DateTime endsAt, int? closesAfterMinutes)
    {
        if (closesAfterMinutes is not int minutes)
            return endsAt;
        var cutoff = startsAt.AddMinutes(minutes);
        return cutoff < endsAt ? cutoff : endsAt;
    }

    /// <summary>Lý do không lưu được, hoặc null nếu hợp lệ.</summary>
    public static string? Problem(int opensBefore, int closesAfter) => opensBefore + closesAfter >= MinimumMinutes ? null
        : $"Cổng soát vé chỉ mở {opensBefore + closesAfter} phút nên khách không kịp vào. Ở Chính sách rạp, tổng " +
          $"\"Mở soát vé sớm\" và \"Đóng soát vé\" phải từ {MinimumMinutes} phút trở lên.";
}
