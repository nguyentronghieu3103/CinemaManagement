using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace Cinema.Web.Controllers;

[Route("auth/external")]
public sealed class CustomerOAuthController(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    CustomerAuthService authService) : Controller
{
    private const string StateCookieName = "Cinema.OAuthState";

    [HttpGet("google")]
    public IActionResult ChallengeGoogle()
    {
        string? clientId = configuration["Authentication:Google:ClientId"];
        string? clientSecret = configuration["Authentication:Google:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            return Redirect($"/Account/Login?oauthError=google_unconfigured&cb={Uri.EscapeDataString(BuildCallbackUrl("google"))}");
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
            return Redirect("/Account/Login?oauthError=google_cancelled");

        if (!ValidateAndClearStateCookie("google", state))
            return Redirect("/Account/Login?oauthError=invalid_state");

        string? clientId = configuration["Authentication:Google:ClientId"];
        string? clientSecret = configuration["Authentication:Google:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return Redirect("/Account/Login?oauthError=google_unconfigured");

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
                return Redirect("/Account/Login?oauthError=google_token_failed");

            using var tokenDoc = JsonDocument.Parse(await tokenRes.Content.ReadAsStringAsync(ct));
            string? accessToken = tokenDoc.RootElement.TryGetProperty("access_token", out var atEl) ? atEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(accessToken))
                return Redirect("/Account/Login?oauthError=google_token_failed");

            using var profileReq = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo");
            profileReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var profileRes = await http.SendAsync(profileReq, ct);
            if (!profileRes.IsSuccessStatusCode)
                return Redirect("/Account/Login?oauthError=google_profile_failed");

            using var profileDoc = JsonDocument.Parse(await profileRes.Content.ReadAsStringAsync(ct));
            string sub = profileDoc.RootElement.TryGetProperty("sub", out var subEl) ? (subEl.GetString() ?? Guid.NewGuid().ToString("N")) : Guid.NewGuid().ToString("N");
            string? email = profileDoc.RootElement.TryGetProperty("email", out var emEl) ? emEl.GetString() : null;
            string? name = profileDoc.RootElement.TryGetProperty("name", out var nmEl) ? nmEl.GetString() : null;

            return await CompleteExternalSignInAsync("Google", email, name, sub, ct);
        }
        catch
        {
            return Redirect("/Account/Login?oauthError=google_failed");
        }
    }

    [HttpGet("facebook")]
    public IActionResult ChallengeFacebook()
    {
        string? appId = configuration["Authentication:Facebook:AppId"];
        string? appSecret = configuration["Authentication:Facebook:AppSecret"];
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appSecret))
        {
            return Redirect($"/Account/Login?oauthError=facebook_unconfigured&cb={Uri.EscapeDataString(BuildCallbackUrl("facebook"))}");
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
            return Redirect("/Account/Login?oauthError=facebook_cancelled");

        if (!ValidateAndClearStateCookie("facebook", state))
            return Redirect("/Account/Login?oauthError=invalid_state");

        string? appId = configuration["Authentication:Facebook:AppId"];
        string? appSecret = configuration["Authentication:Facebook:AppSecret"];
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appSecret))
            return Redirect("/Account/Login?oauthError=facebook_unconfigured");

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
                return Redirect("/Account/Login?oauthError=facebook_token_failed");

            using var tokenDoc = JsonDocument.Parse(await tokenRes.Content.ReadAsStringAsync(ct));
            string? accessToken = tokenDoc.RootElement.TryGetProperty("access_token", out var atEl) ? atEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(accessToken))
                return Redirect("/Account/Login?oauthError=facebook_token_failed");

            string profileUrl = $"https://graph.facebook.com/v21.0/me?fields=id,name,email&access_token={Uri.EscapeDataString(accessToken)}";
            using var profileRes = await http.GetAsync(profileUrl, ct);
            if (!profileRes.IsSuccessStatusCode)
                return Redirect("/Account/Login?oauthError=facebook_profile_failed");

            using var profileDoc = JsonDocument.Parse(await profileRes.Content.ReadAsStringAsync(ct));
            string fbId = profileDoc.RootElement.TryGetProperty("id", out var idEl) ? (idEl.GetString() ?? Guid.NewGuid().ToString("N")) : Guid.NewGuid().ToString("N");
            string? email = profileDoc.RootElement.TryGetProperty("email", out var emEl) ? emEl.GetString() : null;
            string? name = profileDoc.RootElement.TryGetProperty("name", out var nmEl) ? nmEl.GetString() : null;

            return await CompleteExternalSignInAsync("Facebook", email, name, fbId, ct);
        }
        catch
        {
            return Redirect("/Account/Login?oauthError=facebook_failed");
        }
    }

    private async Task<IActionResult> CompleteExternalSignInAsync(
        string provider,
        string? email,
        string? name,
        string externalId,
        CancellationToken ct)
    {
        var result = await authService.LoginOrRegisterExternalAsync(provider, email, name, externalId, ct);
        if (!result.Ok || result.Data is null)
            return Redirect($"/Account/Login?oauthError=account_conflict&msg={Uri.EscapeDataString(result.Error ?? "Không thể đăng nhập.")}");

        var user = result.Data;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserAccountId.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, "Customer"),
            new(CustomerAuth.MemberIdClaim, user.MemberId.ToString()),
            new(CustomerAuth.MemberCodeClaim, user.MemberCode),
            new(CustomerAuth.CredentialVersionClaim, user.CredentialVersion.ToString())
        };
        if (!string.IsNullOrEmpty(user.Email))
            claims.Add(new(ClaimTypes.Email, user.Email));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CustomerAuth.Scheme));
        await HttpContext.SignInAsync(CustomerAuth.Scheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14)
        });

        return Redirect("/Account/Profile");
    }

    private string BuildCallbackUrl(string provider) =>
        $"{Request.Scheme}://{Request.Host}/auth/external/{provider}/callback";

    private string IssueStateCookie(string provider)
    {
        string nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        string value = $"{provider}:{nonce}";
        Response.Cookies.Append(StateCookieName, value, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(10)
        });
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
