namespace Cinema.Web.Services;

/// <summary>Logo rạp do Quản lý tải lên, lưu trong App_Data/branding (PNG hoặc JPEG, tối đa 2 MB).</summary>
public sealed class BrandingStore(IWebHostEnvironment environment)
{
    public const long MaxBytes = 2 * 1024 * 1024;
    private readonly string directory = Path.Combine(environment.ContentRootPath, "App_Data", "branding");

    public (string Path, string ContentType)? FindLogo()
    {
        foreach (var (extension, contentType) in new[] { (".png", "image/png"), (".jpg", "image/jpeg") })
        {
            string path = Path.Combine(directory, "cinema-logo" + extension);
            if (File.Exists(path))
                return (path, contentType);
        }
        return null;
    }

    /// <summary>Địa chỉ logo cho trang web; đổi theo lần tải lên để trình duyệt không dùng logo cũ. Null nếu chưa có logo.</summary>
    public string? LogoUrl() => FindLogo() is { } logo
        ? $"/api/customer/branding/logo?v={File.GetLastWriteTimeUtc(logo.Path).Ticks}"
        : null;

    /// <summary>Trả về thông báo lỗi nếu file không hợp lệ, null nếu đã lưu.</summary>
    public async Task<string?> SaveLogoAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return "Chưa chọn file logo.";
        if (file.Length > MaxBytes)
            return "Logo tối đa 2 MB.";
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        byte[] bytes = buffer.ToArray();
        string? extension = bytes is [0x89, 0x50, 0x4E, 0x47, ..] ? ".png"
            : bytes is [0xFF, 0xD8, 0xFF, ..] ? ".jpg"
            : null;
        if (extension is null)
            return "Logo phải là ảnh PNG hoặc JPG.";

        Directory.CreateDirectory(directory);
        foreach (string old in Directory.GetFiles(directory, "cinema-logo.*"))
            File.Delete(old);
        await File.WriteAllBytesAsync(Path.Combine(directory, "cinema-logo" + extension), bytes, ct);
        return null;
    }
}
