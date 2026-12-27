namespace Cinema.Shared;

public static class CinemaLocalTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    /// <summary>Ngày theo giờ Việt Nam của một thời điểm UTC.</summary>
    public static DateOnly DateOf(DateTime utc) => DateOnly.FromDateTime(utc.Add(Offset));
}
