using Cinema.Web.Authorization;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Logo rạp cho mọi màn hình nội bộ (WinForms). Admin tải logo lên ở AdminSystemController.</summary>
[ApiController]
[Route("api/internal/branding")]
[Authorize(Policy = InternalAuth.Policy)]
public sealed class InternalBrandingController(BrandingStore branding) : ControllerBase
{
    [HttpGet("logo")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Logo() =>
        branding.ReadLogo() is { } logo ? File(logo.Bytes, logo.ContentType) : NotFound();
}
