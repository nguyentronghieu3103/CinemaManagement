namespace Cinema.Shared.DTOs;

/// <summary>Trạng thái cấp phép phim ở cấp hệ thống (cột Movies.LicenseStatus).</summary>
public static class AdminLicenseStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Suspended = "Suspended";
    public const string Withdrawn = "Withdrawn";

    public static readonly IReadOnlyList<string> All = new[] { Pending, Approved, Suspended, Withdrawn };
}

// ---- Danh mục phim & cấp phép ----
public sealed record AdminMovieRow(int Id, string Title, string Genre, short DurationMinutes, string AgeRating,
    string? DistributorName, DateOnly? LicenseStart, DateOnly? LicenseEnd, string LicenseStatus, string ReleaseStatus,
    int Showtimes, int UpcomingShowtimes, bool StoppedByManager);

public sealed record AdminMoviePage(IReadOnlyList<AdminMovieRow> Items, int Total, int Page, int Size,
    IReadOnlyList<string> Genres)
{
    public static string[] SplitGenres(string? text) => (text ?? "").Split(
        [',', ';', '/', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}

public sealed record AdminMovieDetail(int Id, string Title, string Genre, string? Synopsis, string? CastText,
    short DurationMinutes, string AgeRating, string? PosterUrl, string? TrailerUrl, DateOnly? ReleaseDate,
    string? DistributorName, string? ContractNumber, DateOnly? LicenseStart, DateOnly? LicenseEnd,
    string LicenseStatus, string ReleaseStatus, string? ApprovedBy, DateTimeOffset? ApprovedAt,
    int Showtimes, int UpcomingShowtimes, bool StoppedByManager);

/// <summary>Thông tin gốc của phim (Admin nhập). Trạng thái chiếu tự tính theo ngày khởi chiếu và bản quyền.</summary>
public sealed record AdminMovieInput(string Title, string Genre, string? Synopsis, string? CastText,
    short DurationMinutes, string AgeRating, string? PosterUrl, string? TrailerUrl, DateOnly? ReleaseDate);

/// <summary>Bản quyền & cấp phép: nhà phát hành, số hợp đồng, thời hạn và trạng thái cho phép chiếu.</summary>
public sealed record AdminMovieLicenseInput(string? DistributorName, string? ContractNumber, DateOnly? LicenseStart,
    DateOnly? LicenseEnd, string LicenseStatus);

/// <summary>Thêm hoặc sửa phim: thông tin gốc và bản quyền được lưu cùng một lần.</summary>
public sealed record AdminMovieSaveInput(AdminMovieInput Movie, AdminMovieLicenseInput License);

// ---- Nhà phát hành (bảng Distributors; phim liên kết theo tên trong Movies.DistributorName) ----
public sealed record AdminDistributorRow(int Id, string Name, string? ContactName, string? Phone, string? Email,
    string? Note, int Movies, int ApprovedMovies, DateOnly? LatestLicenseEnd);

public sealed record AdminDistributorInput(string Name, string? ContactName, string? Phone, string? Email, string? Note);

// ---- Phòng chiếu ----
/// <summary>
/// Tạo phòng mới và sinh ghế tự động: hàng A.., cột 01..; các hàng từ VipFromRow đến VipToRow là VIP (0 = không có),
/// SweetboxRows hàng cuối là ghế đôi (mỗi ghế chiếm 2 cột). Code để trống thì server tự sinh (P01, P02…).
/// </summary>
public sealed record AdminAuditoriumInput(string Code, string Name, bool Supports3D, short Rows, short Columns,
    short VipFromRow, short VipToRow, short SweetboxRows);

/// <summary>Rows, Columns chỉ đổi được khi phòng chưa từng có suất chiếu; để null thì giữ nguyên.</summary>
public sealed record AdminAuditoriumUpdateInput(string Name, bool Supports3D, bool IsActive, short? Rows = null, short? Columns = null);
