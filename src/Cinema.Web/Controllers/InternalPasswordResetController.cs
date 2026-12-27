using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Cinema.Web.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicy)]
[Route("api/internal/auth/password-reset")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalPasswordResetController(
    InternalPasswordResetService service,
    PasswordResetOtpKey otpKey,
    PasswordResetEmailSender sender,
    InternalPasswordResetQueue queue) : ControllerBase
{
    public const string RateLimitPolicy = "InternalPasswordReset";

    [HttpPost("request")]
    public IActionResult RequestOtp(InternalPasswordResetRequest input)
    {
        if (!otpKey.IsConfigured || !sender.IsConfigured || !queue.TryEnqueue(input.Email.Trim()))
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        return Accepted();
    }

    [HttpPost("verify")]
    public async Task<ActionResult<InternalPasswordResetGrant>> VerifyOtp(
        InternalPasswordResetVerification input, CancellationToken ct)
    {
        if (!otpKey.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        var token = await service.VerifyAsync(input.Email.Trim(), input.Otp, ct);
        return token is null ? BadRequest() : Ok(new InternalPasswordResetGrant(token));
    }

    [HttpPost("complete")]
    public async Task<IActionResult> Complete(InternalPasswordResetCompletion input, CancellationToken ct)
    {
        try
        {
            return await service.CompleteAsync(input.ResetToken, input.NewPassword, ct) ? NoContent() : BadRequest();
        }
        catch (BusinessRuleException ex)
        {
            return Problem(statusCode: ex.Status, detail: ex.Message,
                extensions: new Dictionary<string, object?> { ["code"] = ex.Code });
        }
    }
}
