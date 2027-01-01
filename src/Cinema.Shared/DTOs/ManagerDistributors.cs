namespace Cinema.Shared.DTOs;

/// <summary>Nhà phát hành (bảng Distributors); phim liên kết theo tên trong Movies.DistributorName.</summary>
public sealed record ManagerDistributorRow(int Id, string Name, string? ContactName, string? Phone, string? Email,
    string? Note, int Movies, int ApprovedMovies, DateOnly? LatestLicenseEnd);

public sealed record ManagerDistributorInput(string Name, string? ContactName, string? Phone, string? Email, string? Note);
