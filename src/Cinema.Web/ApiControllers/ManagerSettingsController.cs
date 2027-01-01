using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Thông tin rạp, chính sách rạp và logo.</summary>
[Route(ManagerRoutes.Prefix + "/settings")]
public sealed class ManagerSettingsController(CinemaSettingsService settings, ShowtimeService showtimes,
    BrandingStore branding) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> Get(CancellationToken ct) => RunAsync(_ => settings.GetAsync(ct));

    [HttpPut]
    public Task<IActionResult> Update(ManagerCinemaSettings input, CancellationToken ct) =>
        RunAsync(actor => settings.UpdateAsync(actor, input, ct));

    /// <summary>Suất sắp chiếu nằm ngoài giờ hoạt động đang lưu, để cảnh báo sau khi đổi giờ.</summary>
    [HttpGet("showtimes-outside-hours")]
    public Task<IActionResult> ShowtimesOutsideHours(CancellationToken ct) => RunAsync(_ => showtimes.OutsideHoursAsync(ct));

    [HttpPost("logo")]
    [RequestSizeLimit(BrandingStore.MaxBytes + 64 * 1024)]
    public Task<IActionResult> UploadLogo(IFormFile? file, CancellationToken ct) =>
        RunNoContentAsync(async _ =>
        {
            if (await branding.SaveLogoAsync(file, ct) is { } error)
                throw BusinessRuleException.Invalid("invalid_logo", error);
        });
}
