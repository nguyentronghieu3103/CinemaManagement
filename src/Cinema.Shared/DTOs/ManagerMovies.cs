namespace Cinema.Shared.DTOs;

public static class ManagerMovieStatus
{
    public const string ComingSoon = "ComingSoon";
    public const string NowShowing = "NowShowing";
    public const string Stopped = "Stopped";

    public static readonly IReadOnlyList<string> All = new[] { ComingSoon, NowShowing, Stopped };

    public static string Display(string status) => status switch
    {
        ComingSoon => "Sắp chiếu",
        NowShowing => "Đang chiếu",
        Stopped => "Ngừng chiếu",
        _ => status
    };
}

public sealed record ManagerMovieRow(int Id, string Title, string Genre, int DurationMinutes, string AgeRating,
    DateOnly? LicenseStart, DateOnly? LicenseEnd, string LicenseStatus, string ReleaseStatus, int UpcomingShowtimes);

public sealed record ManagerMoviePage(IReadOnlyList<ManagerMovieRow> Items, int Total, int Page, int Size);

public sealed record ManagerMovieStatusInput(string Status);

/// <summary>ScreenType chỉ có 2D/3D vì CSDL chưa có cột cho IMAX.</summary>
public sealed record ManagerAuditoriumRow(int Id, string Code, string Name, string ScreenType, bool Supports3D,
    int Rows, int Columns, int Seats, int Standard, int Vip, int Sweetbox, int Locked, bool IsActive);

public sealed record ManagerSeat(int SeatId, string Code, int Row, int Column, int ColumnSpan, string SeatType,
    bool IsActive);

public sealed record ManagerSeatMap(int AuditoriumId, string Name, string ScreenType, int Rows, int Columns,
    IReadOnlyList<ManagerSeat> Seats);

/// <summary>IsActive = false nghĩa là ghế hỏng/khóa, POS không bán được.</summary>
public sealed record ManagerSeatChange(int SeatId, string SeatType, bool IsActive);

public sealed record ManagerSeatEdit(int Row, int Column, string SeatType, bool IsActive);

public sealed record ManagerSeatMapInput(IReadOnlyList<ManagerSeatChange>? Seats,
    IReadOnlyList<ManagerSeatEdit>? Edits = null, IReadOnlyList<ManagerSeat>? OriginalSeats = null);
