namespace Cinema.Shared.DTOs;

/// <summary>Trạng thái cấp phép phim (cột Movies.LicenseStatus).</summary>
public static class MovieLicenseStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Suspended = "Suspended";
    public const string Withdrawn = "Withdrawn";

    public static readonly IReadOnlyList<string> All = new[] { Pending, Approved, Suspended, Withdrawn };

    /// <summary>Hai trạng thái còn được chọn. Suspended và Withdrawn chỉ còn ở phim cũ, nay thay bằng "Ngừng chiếu".</summary>
    public static readonly IReadOnlyList<string> Selectable = new[] { Pending, Approved };
}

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
            licenseStatus is MovieLicenseStatus.Suspended or MovieLicenseStatus.Withdrawn)
            return Stopped;
        return licenseStatus == MovieLicenseStatus.Approved && releaseDate <= today && !(licenseStart > today)
            ? NowShowing : ComingSoon;
    }

    /// <summary>Phim còn phép chiếu nhưng Quản lý đang đặt dấu ngừng chiếu; chỉ Quản lý gỡ được bằng "Chiếu lại".</summary>
    public static bool StoppedByManager(string storedStatus, string licenseStatus, DateOnly? licenseEnd, DateOnly today) =>
        storedStatus == Stopped && licenseStatus == MovieLicenseStatus.Approved && !(licenseEnd < today);

    public static string Display(string status) => status switch
    {
        ComingSoon => "Sắp chiếu",
        NowShowing => "Đang chiếu",
        Stopped => "Ngừng chiếu",
        _ => status
    };
}

public sealed record ManagerMovieRow(int Id, string Title, string Genre, short DurationMinutes, string AgeRating,
    string? DistributorName, DateOnly? LicenseStart, DateOnly? LicenseEnd, string LicenseStatus, string ReleaseStatus,
    int Showtimes, int UpcomingShowtimes, bool StoppedByManager);

public sealed record ManagerMoviePage(IReadOnlyList<ManagerMovieRow> Items, int Total, int Page, int Size,
    IReadOnlyList<string> Genres)
{
    public static string[] SplitGenres(string? text) => (text ?? "").Split(
        [',', ';', '/', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}

public sealed record ManagerMovieDetail(int Id, string Title, string Genre, string? Synopsis, string? CastText,
    short DurationMinutes, string AgeRating, string? PosterUrl, string? TrailerUrl, DateOnly? ReleaseDate,
    string? DistributorName, string? ContractNumber, DateOnly? LicenseStart, DateOnly? LicenseEnd,
    string LicenseStatus, string ReleaseStatus, string? ApprovedBy, DateTimeOffset? ApprovedAt,
    int Showtimes, int UpcomingShowtimes, bool StoppedByManager);

/// <summary>Thông tin gốc của phim. Trạng thái chiếu tự tính theo ngày khởi chiếu và bản quyền.</summary>
public sealed record ManagerMovieInput(string Title, string Genre, string? Synopsis, string? CastText,
    short DurationMinutes, string AgeRating, string? PosterUrl, string? TrailerUrl, DateOnly? ReleaseDate);

/// <summary>Bản quyền & cấp phép: nhà phát hành, số hợp đồng, thời hạn và trạng thái cho phép chiếu.</summary>
public sealed record ManagerMovieLicenseInput(string? DistributorName, string? ContractNumber, DateOnly? LicenseStart,
    DateOnly? LicenseEnd, string LicenseStatus);

/// <summary>Thêm hoặc sửa phim: thông tin gốc và bản quyền được lưu cùng một lần.</summary>
public sealed record ManagerMovieSaveInput(ManagerMovieInput Movie, ManagerMovieLicenseInput License);

/// <summary>true = ngừng chiếu sớm, false = chiếu lại (trạng thái tiếp tục theo ngày).</summary>
public sealed record ManagerMovieStopInput(bool Stopped);
