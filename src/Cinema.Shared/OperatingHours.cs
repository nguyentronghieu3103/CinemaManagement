namespace Cinema.Shared;

/// <summary>Giờ hoạt động của rạp. Đóng cửa sớm hơn giờ mở cửa nghĩa là đóng vào ngày hôm sau (ví dụ 10:00 đến 02:00).</summary>
public readonly record struct OperatingHours(TimeOnly Opens, TimeOnly Closes)
{
    /// <summary>Mặc định khi rạp chưa lưu cấu hình.</summary>
    public static readonly OperatingHours Default = new(new TimeOnly(8, 0), new TimeOnly(23, 0));

    /// <summary>Suất chỉ cần bắt đầu trong giờ hoạt động; giờ kết thúc được phép qua giờ đóng cửa.</summary>
    public bool CanStartAt(TimeOnly start) => start.IsBetween(Opens, Closes);

    public override string ToString() => $"{Opens:HH:mm} đến {Closes:HH:mm}{(Closes < Opens ? " hôm sau" : "")}";

    public string Problem(TimeOnly start) =>
        $"Giờ bắt đầu {start:HH:mm} nằm ngoài giờ hoạt động của rạp. Chọn giờ bắt đầu từ {Opens:HH:mm} đến trước {Closes:HH:mm}{(Closes < Opens ? " hôm sau" : "")}.";
}
