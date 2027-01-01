using Cinema.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers;

/// <summary>
/// Logo rạp cho web khách và mọi màn hình WinForms, kể cả trước khi đăng nhập nên không yêu cầu tài khoản.
/// Quản lý tải logo lên ở ManagerSettingsController.
/// </summary>
[ApiController]
[Route("api/customer/branding")]
public sealed class BrandingController(BrandingStore branding) : ControllerBase
{
    [HttpGet("logo")]
    public IActionResult Logo()
    {
        if (branding.FindLogo() is not { } logo)
            return NotFound();
        // Trình duyệt được giữ bản cũ nhưng phải hỏi lại máy chủ (Last-Modified) trước khi dùng.
        Response.Headers.CacheControl = "no-cache";
        return PhysicalFile(logo.Path, logo.ContentType);
    }
}
