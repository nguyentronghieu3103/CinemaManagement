using System.Net;
using System.Net.Http.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

internal sealed class InternalAuthApiClient : IDisposable
{
    private const string ResetPath = "api/internal/auth/password-reset/";

    private readonly SessionHandler session;
    private readonly HttpClient http;

    internal InternalAuthApiClient(Uri baseAddress)
    {
        session = new SessionHandler(new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false
        });
        // SessionHandler tự giới hạn 15 giây cho mỗi lần gửi (riêng sao lưu và phục hồi được chờ lâu hơn).
        http = new HttpClient(session) { BaseAddress = baseAddress, Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <summary>Tên đăng nhập của phiên hiện tại, dùng khi đăng nhập lại tại chỗ.</summary>
    internal string LoginName { get; private set; } = string.Empty;

    internal void SetRelogin(Func<Task<bool>>? prompt) => session.SetRelogin(prompt);

    internal InternalPosApiClient CreatePosClient() => new(http);

    /// <summary>Logo rạp, đọc được cả khi chưa đăng nhập.</summary>
    internal Task<byte[]?> GetLogoAsync(CancellationToken ct) => CinemaLogoApi.GetAsync(http, ct);

    public async Task<(InternalUser? User, bool MustChangePassword, string? Error)> LoginWithStatusAsync(
        InternalLoginRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/auth/login", request, ct);
        if (response.StatusCode != HttpStatusCode.OK)
            return (null, false, response.StatusCode == HttpStatusCode.TooManyRequests
                ? "Thử quá nhiều lần. Chờ một phút rồi đăng nhập lại."
                : "Tên đăng nhập hoặc mật khẩu không hợp lệ.");
        var result = await response.Content.ReadFromJsonAsync<InternalLoginResponse>(ct);
        LoginName = request.LoginName;
        return result is null ? (null, false, "Phản hồi đăng nhập không hợp lệ.") :
            (new InternalUser(result.UserAccountId, result.DisplayName, result.RoleCode), result.MustChangePassword, null);
    }

    /// <summary>Bỏ phiên vừa đăng nhập nhầm người, giữ tên đăng nhập của người đang làm việc.</summary>
    internal async Task DiscardLoginAsync(string loginName)
    {
        LoginName = loginName;
        await LogoutAsync();
    }

    public async Task<HttpStatusCode> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/auth/change-password",
            new InternalChangePasswordRequest(currentPassword, newPassword), ct);
        return response.StatusCode;
    }

    public async Task<(InternalUser? User, string? Error)> LoginAsync(
        InternalLoginRequest request, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync("api/internal/auth/login", request, cancellationToken);

        return response.StatusCode switch
        {
            HttpStatusCode.OK =>
                (await response.Content.ReadFromJsonAsync<InternalUser>(cancellationToken), null),
            HttpStatusCode.BadRequest => (null, "Vui lòng kiểm tra lại thông tin đã nhập."),
            HttpStatusCode.Unauthorized => (null, "Tên đăng nhập hoặc mật khẩu không hợp lệ."),
            HttpStatusCode.Forbidden => (null, "Cần đổi mật khẩu. Hãy liên hệ quản trị viên."),
            _ => (null, "Máy chủ chưa thể xử lý yêu cầu đăng nhập.")
        };
    }

    public async Task LogoutAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            using var response = await http.PostAsync("api/internal/auth/logout", null, timeout.Token)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            // The desktop still discards its cookie when this client is disposed.
        }
    }

    public async Task<HttpStatusCode> RequestPasswordResetAsync(string email, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(ResetPath + "request", new InternalPasswordResetRequest(email), ct);
        return response.StatusCode;
    }

    public async Task<(HttpStatusCode Status, string? ResetToken)> VerifyPasswordResetAsync(
        string email, string otp, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            ResetPath + "verify", new InternalPasswordResetVerification(email, otp), ct);
        var grant = response.StatusCode == HttpStatusCode.OK
            ? await response.Content.ReadFromJsonAsync<InternalPasswordResetGrant>(ct)
            : null;
        return (response.StatusCode, grant?.ResetToken);
    }

    public async Task<HttpStatusCode> CompletePasswordResetAsync(string token, string password, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            ResetPath + "complete", new InternalPasswordResetCompletion(token, password), ct);
        return response.StatusCode;
    }

    public void Dispose() => http.Dispose();
}
