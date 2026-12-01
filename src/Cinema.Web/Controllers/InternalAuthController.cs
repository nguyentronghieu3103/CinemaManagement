using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/auth")]
[Authorize(Policy = InternalAuth.Policy)]
public sealed class InternalAuthController(InternalAuthService auth) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<InternalUser>> Login(
        InternalLoginRequest input, CancellationToken cancellationToken)
    {
        var (user, mustChangePassword, credentialVersion) =
            await auth.AuthenticateAsync(input, cancellationToken);

        if (mustChangePassword)
            return StatusCode(StatusCodes.Status403Forbidden);

        if (user is null)
            return Unauthorized();

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, user.UserAccountId.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Role, user.RoleCode),
            new(InternalAuth.CredentialVersionClaim, credentialVersion.ToString())
        ];

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(claims, InternalAuth.Scheme));

        await HttpContext.SignInAsync(InternalAuth.Scheme, principal);
        return Ok(user);
    }

    [HttpGet("me")]
    public ActionResult<InternalUser> Me()
    {
        return Ok(new InternalUser(
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            User.FindFirstValue(ClaimTypes.Name)!,
            User.FindFirstValue(ClaimTypes.Role)!));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(InternalAuth.Scheme);
        return NoContent();
    }
}
