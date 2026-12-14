using System.Net;
using System.Net.Http.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

internal sealed class InternalAuthApiClient(Uri baseAddress) : IDisposable
{
    private const string ResetPath = "api/internal/auth/password-reset/";

    private readonly HttpClient http = new(new HttpClientHandler
    {
        CookieContainer = new CookieContainer(),
        AllowAutoRedirect = false
    })
    {
        BaseAddress = baseAddress,
        Timeout = TimeSpan.FromSeconds(15)
    };

    internal InternalPosApiClient CreatePosClient() => new(http);

    public async Task<(InternalUser? User, bool MustChangePassword, string? Error)> LoginWithStatusAsync(
        InternalLoginRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/internal/auth/login", request, ct);
        if (response.StatusCode != HttpStatusCode.OK)
            return (null, false, "Tên đăng nhập hoặc mật khẩu không hợp lệ.");
        var result = await response.Content.ReadFromJsonAsync<InternalLoginResponse>(ct);
        return result is null ? (null, false, "Phản hồi đăng nhập không hợp lệ.") :
            (new InternalUser(result.UserAccountId, result.DisplayName, result.RoleCode), result.MustChangePassword, null);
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
