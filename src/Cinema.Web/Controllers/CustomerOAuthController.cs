using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Cinema.Web.Controllers;

public sealed record CustomerExternalCompleteRequest(string? Phone);

[Route("auth/external")]
public sealed class CustomerOAuthController(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    IDataProtectionProvider dataProtection,
    CustomerAuthService authService) : Controller
{
    private const string StateCookieName = "Cinema.OAuthState";
    private const string NextCookieName = "Cinema.OAuthNext";
    private const string PendingCookieName = "Cinema.OAuthPending";

    private readonly ITimeLimitedDataProtector pendingProtector =
        dataProtection.CreateProtector("Cinema.Customer.ExternalSignup").ToTimeLimitedDataProtector();

    [HttpGet("google")]
    public IActionResult ChallengeGoogle([FromQuery] string? next)
    {
        RememberNext(next);
        string? clientId = configuration["Authentication:Google:ClientId"];
        string? clientSecret = configuration["Authentication:Google:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            return LoginError("google_unconfigured", $"&cb={Uri.EscapeDataString(BuildCallbackUrl("google"))}");
        }

        string state = IssueStateCookie("google");
        string redirectUri = BuildCallbackUrl("google");
        string authUrl =
            "https://accounts.google.com/o/oauth2/v2/auth" +
            $"?client_id={Uri.EscapeDataString(clientId.Trim())}" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
            "&response_type=code" +
            "&scope=openid%20email%20profile" +
            "&prompt=select_account" +
            $"&state={Uri.EscapeDataString(state)}";

        return Redirect(authUrl);
    }

    [HttpGet("google/callback")]
    public async Task<IActionResult> GoogleCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(error) || string.IsNullOrWhiteSpace(code))
            return LoginError("google_cancelled");

        if (!ValidateAndClearStateCookie("google", state))
            return LoginError("invalid_state");

        string? clientId = configuration["Authentication:Google:ClientId"];
        string? clientSecret = configuration["Authentication:Google:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return LoginError("google_unconfigured");

        try
        {
            var http = httpClientFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(15);

            using var tokenContent = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = clientId.Trim(),
                ["client_secret"] = clientSecret.Trim(),
                ["redirect_uri"] = BuildCallbackUrl("google"),
                ["grant_type"] = "authorization_code"
            });

            using var tokenRes = await http.PostAsync("https://oauth2.googleapis.com/token", tokenContent, ct);
            if (!tokenRes.IsSuccessStatusCode)
                return LoginError("google_token_failed");

            using var tokenDoc = JsonDocument.Parse(await tokenRes.Content.ReadAsStringAsync(ct));
            string? accessToken = tokenDoc.RootElement.TryGetProperty("access_token", out var atEl) ? atEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(accessToken))
                return LoginError("google_token_failed");

            using var profileReq = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo");
            profileReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var profileRes = await http.SendAsync(profileReq, ct);
            if (!profileRes.IsSuccessStatusCode)
                return LoginError("google_profile_failed");

            using var profileDoc = JsonDocument.Parse(await profileRes.Content.ReadAsStringAsync(ct));
            string sub = profileDoc.RootElement.TryGetProperty("sub", out var subEl) ? (subEl.GetString() ?? Guid.NewGuid().ToString("N")) : Guid.NewGuid().ToString("N");
            string? email = profileDoc.RootElement.TryGetProperty("email", out var emEl) ? emEl.GetString() : null;
            string? name = profileDoc.RootElement.TryGetProperty("name", out var nmEl) ? nmEl.GetString() : null;

            return await CompleteExternalSignInAsync("Google", email, name, sub, ct);
        }
        catch
        {
            return LoginError("google_failed");
        }
    }

    [HttpGet("facebook")]
    public IActionResult ChallengeFacebook([FromQuery] string? next)
    {
        RememberNext(next);
        string? appId = configuration["Authentication:Facebook:AppId"];
        string? appSecret = configuration["Authentication:Facebook:AppSecret"];
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appSecret))
        {
            return LoginError("facebook_unconfigured", $"&cb={Uri.EscapeDataString(BuildCallbackUrl("facebook"))}");
        }

        string state = IssueStateCookie("facebook");
        string redirectUri = BuildCallbackUrl("facebook");
        string authUrl =
            "https://www.facebook.com/v21.0/dialog/oauth" +
            $"?client_id={Uri.EscapeDataString(appId.Trim())}" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
            "&scope=email,public_profile" +
            $"&state={Uri.EscapeDataString(state)}";

        return Redirect(authUrl);
    }

    [HttpGet("facebook/callback")]
    public async Task<IActionResult> FacebookCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(error) || string.IsNullOrWhiteSpace(code))
            return LoginError("facebook_cancelled");

        if (!ValidateAndClearStateCookie("facebook", state))
            return LoginError("invalid_state");

        string? appId = configuration["Authentication:Facebook:AppId"];
        string? appSecret = configuration["Authentication:Facebook:AppSecret"];
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appSecret))
            return LoginError("facebook_unconfigured");

        try
        {
            var http = httpClientFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(15);

            string tokenUrl =
                "https://graph.facebook.com/v21.0/oauth/access_token" +
                $"?client_id={Uri.EscapeDataString(appId.Trim())}" +
                $"&redirect_uri={Uri.EscapeDataString(BuildCallbackUrl("facebook"))}" +
                $"&client_secret={Uri.EscapeDataString(appSecret.Trim())}" +
                $"&code={Uri.EscapeDataString(code)}";

            using var tokenRes = await http.GetAsync(tokenUrl, ct);
            if (!tokenRes.IsSuccessStatusCode)
                return LoginError("facebook_token_failed");

            using var tokenDoc = JsonDocument.Parse(await tokenRes.Content.ReadAsStringAsync(ct));
            string? accessToken = tokenDoc.RootElement.TryGetProperty("access_token", out var atEl) ? atEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(accessToken))
                return LoginError("facebook_token_failed");

            string profileUrl = $"https://graph.facebook.com/v21.0/me?fields=id,name,email&access_token={Uri.EscapeDataString(accessToken)}";
            using var profileRes = await http.GetAsync(profileUrl, ct);
            if (!profileRes.IsSuccessStatusCode)
                return LoginError("facebook_profile_failed");

            using var profileDoc = JsonDocument.Parse(await profileRes.Content.ReadAsStringAsync(ct));
            string fbId = profileDoc.RootElement.TryGetProperty("id", out var idEl) ? (idEl.GetString() ?? Guid.NewGuid().ToString("N")) : Guid.NewGuid().ToString("N");
            string? email = profileDoc.RootElement.TryGetProperty("email", out var emEl) ? emEl.GetString() : null;
            string? name = profileDoc.RootElement.TryGetProperty("name", out var nmEl) ? nmEl.GetString() : null;

            return await CompleteExternalSignInAsync("Facebook", email, name, fbId, ct);
        }
        catch
        {
            return LoginError("facebook_failed");
        }
    }

    private async Task<IActionResult> CompleteExternalSignInAsync(
        string provider,
        string? email,
        string? name,
        string externalId,
        CancellationToken ct)
    {
        var identity = new CustomerExternalIdentity(provider, email, name, externalId);
        var result = await authService.LoginExternalAsync(identity, ct);
        if (!result.Ok)
            return LoginError("account_conflict", $"&msg={Uri.EscapeDataString(result.Error ?? "Không thể đăng nhập.")}");

        if (result.Data is null)
        {
            // Lần đầu: chưa tạo hồ sơ, giữ thông tin đã xác thực trong cookie mã hóa cho tới khi khách nhập số điện thoại
            Response.Cookies.Append(PendingCookieName,
                pendingProtector.Protect(JsonSerializer.Serialize(identity), PendingLifetime), ShortCookie(PendingLifetime));
            return Redirect("/auth/external/complete");
        }

        await CustomerAuthApiController.SignInAsync(HttpContext, result.Data, rememberMe: true);
        return Redirect(TakeNext() ?? "/Account/Profile");
    }

    private static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(15);

    [HttpGet("complete")]
    public IActionResult Complete() => ReadPending() is { } identity
        ? View("~/Views/Account/ExternalComplete.cshtml", identity)
        : LoginError("invalid_state");

    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("complete")]
    public async Task<IActionResult> Complete([FromBody] CustomerExternalCompleteRequest req, CancellationToken ct)
    {
        if (ReadPending() is not { } identity)
            return BadRequest(new { message = "Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại từ đầu." });

        try
        {
            var result = await authService.RegisterExternalAsync(identity, req.Phone, ct);
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể tạo hồ sơ." });

            Response.Cookies.Delete(PendingCookieName);
            await CustomerAuthApiController.SignInAsync(HttpContext, result.Data, rememberMe: true);
            return Ok(new { user = result.Data, next = TakeNext() ?? "/Account/Profile" });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Số điện thoại hoặc email vừa được đăng ký. Vui lòng kiểm tra lại." });
        }
    }

    private CustomerExternalIdentity? ReadPending()
    {
        if (Request.Cookies[PendingCookieName] is not { Length: > 0 } value)
            return null;
        try
        {
            return JsonSerializer.Deserialize<CustomerExternalIdentity>(pendingProtector.Unprotect(value));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IActionResult LoginError(string code, string extra = "")
    {
        string next = Request.Cookies[NextCookieName] is { } value && Url.IsLocalUrl(value) ? $"&next={Uri.EscapeDataString(value)}" : "";
        return Redirect($"/Account/Login?oauthError={code}{extra}{next}");
    }

    private void RememberNext(string? next)
    {
        if (Url.IsLocalUrl(next))
            Response.Cookies.Append(NextCookieName, next, ShortCookie(TimeSpan.FromMinutes(30)));
        else
            Response.Cookies.Delete(NextCookieName);
    }

    private string? TakeNext()
    {
        string? next = Request.Cookies[NextCookieName];
        Response.Cookies.Delete(NextCookieName);
        return Url.IsLocalUrl(next) ? next : null;
    }

    private CookieOptions ShortCookie(TimeSpan lifetime) => new()
    {
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = Request.IsHttps,
        MaxAge = lifetime
    };

    private string BuildCallbackUrl(string provider) =>
        $"{Request.Scheme}://{Request.Host}/auth/external/{provider}/callback";

    private string IssueStateCookie(string provider)
    {
        string nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        string value = $"{provider}:{nonce}";
        Response.Cookies.Append(StateCookieName, value, ShortCookie(TimeSpan.FromMinutes(10)));
        return nonce;
    }

    private bool ValidateAndClearStateCookie(string provider, string? returnedState)
    {
        string? stored = Request.Cookies[StateCookieName];
        Response.Cookies.Delete(StateCookieName);
        if (string.IsNullOrWhiteSpace(stored) || string.IsNullOrWhiteSpace(returnedState))
            return false;
        return string.Equals(stored, $"{provider}:{returnedState}", StringComparison.Ordinal);
    }
}
