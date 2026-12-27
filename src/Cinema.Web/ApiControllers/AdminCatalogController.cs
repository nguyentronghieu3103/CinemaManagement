using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Danh mục phim &amp; cấp phép, nhà phát hành, phòng chiếu (cấp hệ thống, chỉ Admin).</summary>
[Route(AdminApiControllerBase.Prefix)]
public sealed class AdminCatalogController(AdminCatalogService catalog, AuditoriumService rooms,
    ShowtimeService showtimes) : AdminApiControllerBase
{
    // ---- Phim ----
    [HttpGet("movies")]
    public Task<IActionResult> Movies([FromQuery] string? search, [FromQuery] string? licenseStatus,
        [FromQuery] string? distributor, [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default) =>
        RunAsync(_ => catalog.MoviesAsync(search, licenseStatus, distributor, page, size, ct));

    [HttpGet("movies/{id:int}")]
    public Task<IActionResult> Movie(int id, CancellationToken ct) => RunAsync(_ => catalog.MovieAsync(id, ct));

    [HttpPost("movies")]
    public Task<IActionResult> CreateMovie(AdminMovieSaveInput input, CancellationToken ct) =>
        RunAsync(actor => catalog.CreateMovieAsync(actor, input, ct));

    [HttpPut("movies/{id:int}")]
    public Task<IActionResult> UpdateMovie(int id, AdminMovieSaveInput input, CancellationToken ct) =>
        RunAsync(actor => catalog.UpdateMovieAsync(actor, id, input, ct));

    [HttpDelete("movies/{id:int}")]
    public Task<IActionResult> DeleteMovie(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => catalog.DeleteMovieAsync(actor, id, ct));

    // ---- Nhà phát hành ----
    [HttpGet("distributors")]
    public Task<IActionResult> Distributors(CancellationToken ct) => RunAsync(_ => catalog.DistributorsAsync(ct));

    [HttpPost("distributors")]
    public Task<IActionResult> CreateDistributor(AdminDistributorInput input, CancellationToken ct) =>
        RunAsync(actor => catalog.CreateDistributorAsync(actor, input, ct));

    [HttpPut("distributors/{id:int}")]
    public Task<IActionResult> UpdateDistributor(int id, AdminDistributorInput input, CancellationToken ct) =>
        RunAsync(actor => catalog.UpdateDistributorAsync(actor, id, input, ct));

    [HttpDelete("distributors/{id:int}")]
    public Task<IActionResult> DeleteDistributor(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => catalog.DeleteDistributorAsync(actor, id, ct));

    // ---- Phòng chiếu ----
    [HttpGet("auditoriums")]
    public Task<IActionResult> Auditoriums(CancellationToken ct) => RunAsync(_ => rooms.ListAsync(ct));

    [HttpGet("auditoriums/next-code")]
    public Task<IActionResult> NextAuditoriumCode(CancellationToken ct) =>
        RunAsync(async _ => new { Code = await catalog.NextAuditoriumCodeAsync(ct) });

    [HttpPost("auditoriums")]
    public Task<IActionResult> CreateAuditorium(AdminAuditoriumInput input, CancellationToken ct) =>
        RunAsync(actor => catalog.CreateAuditoriumAsync(actor, input, ct));

    [HttpPut("auditoriums/{id:int}")]
    public Task<IActionResult> UpdateAuditorium(int id, AdminAuditoriumUpdateInput input, CancellationToken ct) =>
        RunAsync(actor => catalog.UpdateAuditoriumAsync(actor, id, input, ct));

    /// <summary>Suất sắp chiếu nằm ngoài giờ hoạt động đang lưu, để cảnh báo sau khi Admin đổi giờ.</summary>
    [HttpGet("settings/showtimes-outside-hours")]
    public Task<IActionResult> ShowtimesOutsideHours(CancellationToken ct) => RunAsync(_ => showtimes.OutsideHoursAsync(ct));

    [HttpDelete("auditoriums/{id:int}")]
    public Task<IActionResult> DeleteAuditorium(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => catalog.DeleteAuditoriumAsync(actor, id, ct));
}
