using System.Net;

namespace Cinema.WinForms.ApiClients;

/// <summary>Đọc logo rạp do Quản lý tải lên. API công khai nên màn hình đăng nhập cũng dùng được.</summary>
internal static class CinemaLogoApi
{
    /// <summary>Trả về null nếu rạp chưa tải logo lên.</summary>
    internal static async Task<byte[]?> GetAsync(HttpClient http, CancellationToken ct)
    {
        using var response = await http.GetAsync("api/customer/branding/logo", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(ct);
    }
}
