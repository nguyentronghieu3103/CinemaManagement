namespace Cinema.Shared.DTOs;

public static class ManagerMovieStatus
{
    public const string ComingSoon = "ComingSoon";
    public const string NowShowing = "NowShowing";
    public const string Stopped = "Stopped";

    public static readonly IReadOnlyList<string> All = new[] { ComingSoon, NowShowing, Stopped };

    /// <summary>
    /// Trạng thái chiếu trong ngày, tính từ ngày khởi chiếu và thời hạn bản quyền. Cột Movies.ReleaseStatus chỉ còn
    /// ý nghĩa khi bằng Stopped (chỉ Quản lý đặt và gỡ); giá trị khác nghĩa là chạy theo ngày.
    /// Khi đổi quy tắc, sửa cả MovieStatusQueries (bản chạy trong SQL).
    /// </summary>
    public static string Current(string storedStatus, string licenseStatus, DateOnly? releaseDate,
        DateOnly? licenseStart, DateOnly? licenseEnd, DateOnly today)
    {
        if (storedStatus == Stopped || licenseEnd < today ||
            licenseStatus is AdminLicenseStatus.Suspended or AdminLicenseStatus.Withdrawn)
            return Stopped;
        return licenseStatus == AdminLicenseStatus.Approved && releaseDate <= today && !(licenseStart > today)
            ? NowShowing : ComingSoon;
    }

    /// <summary>Phim còn phép chiếu nhưng Quản lý đang đặt dấu ngừng chiếu; chỉ Quản lý gỡ được bằng "Chiếu lại".</summary>
    public static bool StoppedByManager(string storedStatus, string licenseStatus, DateOnly? licenseEnd, DateOnly today) =>
        storedStatus == Stopped && licenseStatus == AdminLicenseStatus.Approved && !(licenseEnd < today);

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

/// <summary>true = ngừng chiếu sớm, false = chiếu lại (trạng thái tiếp tục theo ngày).</summary>
public sealed record ManagerMovieStopInput(bool Stopped);

/// <summary>ScreenType chỉ có 2D/3D vì CSDL chưa có cột cho IMAX.</summary>
public sealed record ManagerAuditoriumRow(int Id, string Code, string Name, string ScreenType, bool Supports3D,
    int Rows, int Columns, int Seats, int Standard, int Vip, int Sweetbox, int Locked, bool IsActive, bool HasShowtimes);

public sealed record ManagerSeat(int SeatId, string Code, int Row, int Column, int ColumnSpan, string SeatType,
    bool IsActive);

public sealed record ManagerSeatMap(int AuditoriumId, string Name, string ScreenType, int Rows, int Columns,
    IReadOnlyList<ManagerSeat> Seats);

/// <summary>IsActive = false nghĩa là ghế hỏng/khóa, POS không bán được.</summary>
public sealed record ManagerSeatChange(int SeatId, string SeatType, bool IsActive);

public sealed record ManagerSeatEdit(int Row, int Column, string SeatType, bool IsActive);

public sealed record ManagerSeatMapInput(IReadOnlyList<ManagerSeatChange>? Seats,
    IReadOnlyList<ManagerSeatEdit>? Edits = null, IReadOnlyList<ManagerSeat>? OriginalSeats = null,
    IReadOnlyList<int>? RefundOrderIds = null, string? LockReason = null);

/// <summary>Hóa đơn có vé ở ghế sắp bị khóa. SkipReason khác null nghĩa là không tạo khoản hoàn cho hóa đơn này.</summary>
public sealed record ManagerSeatLockImpact(int OrderId, string OrderCode, string Tickets, string Seats, string Movie,
    DateTimeOffset StartsAt, string? Customer, decimal RefundAmount, string? SkipReason);
