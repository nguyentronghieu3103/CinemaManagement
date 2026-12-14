using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer/auth")]
public sealed class CustomerAuthApiController(CustomerAuthService authService) : ControllerBase
{
    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] CustomerRegisterRequest req, CancellationToken ct)
    {
        try
        {
            var result = await authService.RegisterAsync(req, ct);
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Đăng ký thất bại." });

            await SignInCustomerAsync(result.Data, rememberMe: true);
            return Ok(new { user = result.Data });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Số điện thoại hoặc Email vừa được đăng ký. Vui lòng kiểm tra lại." });
        }
    }

    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] CustomerLoginRequest req, CancellationToken ct)
    {
        var result = await authService.LoginAsync(req, ct);
        if (!result.Ok || result.Data is null)
            return Unauthorized(new { message = result.Error ?? "Đăng nhập thất bại." });

        await SignInCustomerAsync(result.Data, req.RememberMe);
        return Ok(new { user = result.Data });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CustomerAuth.Scheme);
        return Ok(new { ok = true });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var authResult = await HttpContext.AuthenticateAsync(CustomerAuth.Scheme);
        if (!authResult.Succeeded || authResult.Principal is null)
            return Ok(new { authenticated = false, user = (CustomerUserDto?)null });

        if (!int.TryParse(authResult.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            return Ok(new { authenticated = false, user = (CustomerUserDto?)null });

        var user = await authService.GetUserSummaryAsync(userId, ct);
        if (user is null)
        {
            await HttpContext.SignOutAsync(CustomerAuth.Scheme);
            return Ok(new { authenticated = false, user = (CustomerUserDto?)null });
        }

        return Ok(new { authenticated = true, user });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpGet("profile")]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Phiên đăng nhập hết hạn." });

        var detail = await authService.GetProfileDetailAsync(userId, ct);
        if (detail is null)
            return NotFound(new { message = "Không tìm thấy hồ sơ hội viên." });

        return Ok(detail);
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] CustomerUpdateProfileRequest req, CancellationToken ct)
    {
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Phiên đăng nhập hết hạn." });

        try
        {
            var result = await authService.UpdateProfileAsync(userId, req, ct);
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể cập nhật hồ sơ." });

            await SignInCustomerAsync(result.Data, rememberMe: true);
            return Ok(new { user = result.Data });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Số điện thoại hoặc Email này đã tồn tại trên hệ thống." });
        }
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("redeem")]
    public async Task<IActionResult> Redeem([FromBody] CustomerRedeemRequest req, CancellationToken ct)
    {
        if (!TryGetCurrentUserId(out int userId))
            return Unauthorized(new { message = "Phiên đăng nhập hết hạn." });

        try
        {
            var result = await authService.RedeemPointsAsync(userId, req, ct);
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Đổi điểm thất bại." });

            return Ok(result.Data);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Giao dịch đổi điểm đang được xử lý. Vui lòng thử lại." });
        }
    }

    private bool TryGetCurrentUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private async Task SignInCustomerAsync(CustomerUserDto user, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserAccountId.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, "Customer"),
            new(CustomerAuth.MemberIdClaim, user.MemberId.ToString()),
            new(CustomerAuth.MemberCodeClaim, user.MemberCode)
        };
        if (!string.IsNullOrEmpty(user.Email))
            claims.Add(new(ClaimTypes.Email, user.Email));

        var identity = new ClaimsIdentity(claims, CustomerAuth.Scheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CustomerAuth.Scheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(rememberMe ? 14 : 1)
            });
    }
}
