using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Controllers;

public sealed record CustomerSendOtpRequest(string Email);
public sealed record CustomerResetPasswordRequest(string Email, string OtpCode, string NewPassword);

[ApiController]
[Route("api/customer/auth")]
public sealed class CustomerAuthApiController(
    CustomerAuthService authService,
    CustomerOtpStore otpStore,
    PasswordResetEmailSender emailSender,
    IHostEnvironment environment) : ControllerBase
{
    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("register/send-otp")]
    public async Task<IActionResult> SendRegisterOtp([FromBody] CustomerSendOtpRequest req, CancellationToken ct)
    {
        string email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(email) || !email.Contains('@'))
            return BadRequest(new { message = "Vui lòng nhập địa chỉ email hợp lệ." });

        bool available = await authService.IsEmailAvailableForRegistrationAsync(email, ct);
        if (!available)
            return BadRequest(new { message = "Email này đã được đăng ký tài khoản hoặc không hợp lệ." });

        return await IssueAndSendOtpAsync("register", email, ct);
    }

    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] CustomerRegisterRequest req, CancellationToken ct)
    {
        string email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        var otpCheck = otpStore.VerifyAndConsume("register", email, req.OtpCode);
        if (!otpCheck.Ok)
            return BadRequest(new { message = otpCheck.Error ?? "Mã OTP xác thực email không hợp lệ." });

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
    [HttpPost("forgot-password/send-otp")]
    public async Task<IActionResult> SendForgotPasswordOtp([FromBody] CustomerSendOtpRequest req, CancellationToken ct)
    {
        string email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(email) || !email.Contains('@'))
            return BadRequest(new { message = "Vui lòng nhập địa chỉ email hợp lệ." });

        bool exists = await authService.CustomerEmailExistsAsync(email, ct);
        if (!exists)
            return NotFound(new { message = "Không tìm thấy tài khoản hội viên nào sử dụng email này." });

        return await IssueAndSendOtpAsync("reset", email, ct);
    }

    [EnableRateLimiting(CustomerAuth.AuthRateLimitPolicy)]
    [HttpPost("forgot-password/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] CustomerResetPasswordRequest req, CancellationToken ct)
    {
        string email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
        var otpCheck = otpStore.VerifyAndConsume("reset", email, req.OtpCode);
        if (!otpCheck.Ok)
            return BadRequest(new { message = otpCheck.Error ?? "Mã OTP không hợp lệ." });

        var result = await authService.ResetPasswordByEmailAsync(email, req.NewPassword, ct);
        if (!result.Ok)
            return BadRequest(new { message = result.Error ?? "Không thể đặt lại mật khẩu." });

        return Ok(new { ok = true, message = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập bằng mật khẩu mới ngay bây giờ." });
    }

    private async Task<IActionResult> IssueAndSendOtpAsync(string purpose, string email, CancellationToken ct)
    {
        var issued = otpStore.Issue(purpose, email);
        if (!issued.Ok || issued.Otp is null)
            return BadRequest(new { message = issued.Error ?? "Không thể phát hành mã OTP." });

        if (emailSender.IsConfigured)
        {
            try
            {
                await emailSender.SendAsync(email, issued.Otp, ct);
                return Ok(new
                {
                    sent = true,
                    delivery = "email",
                    message = $"Mã OTP 6 số đã được gửi tới email {email} (hiệu lực 5 phút)."
                });
            }
            catch
            {
                if (!environment.IsDevelopment())
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Không thể gửi email OTP lúc này. Vui lòng thử lại sau." });
            }
        }

        if (environment.IsDevelopment())
        {
            return Ok(new
            {
                sent = true,
                delivery = "dev",
                devOtp = issued.Otp,
                message = $"Mã OTP xác thực (môi trường Dev — chưa cấu hình Gmail SMTP): {issued.Otp} (hiệu lực 5 phút)."
            });
        }

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Dịch vụ gửi Email OTP chưa được cấu hình." });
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
