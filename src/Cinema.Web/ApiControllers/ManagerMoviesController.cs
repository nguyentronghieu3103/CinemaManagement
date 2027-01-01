using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Danh mục phim, bản quyền và ngừng chiếu sớm.</summary>
[Route(ManagerRoutes.Prefix + "/movies")]
public sealed class ManagerMoviesController(MovieService movies) : ManagerApiControllerBase
{
    /// <summary>status: ComingSoon | NowShowing | Stopped; licenseStatus: Pending | Approved… (bỏ trống = tất cả).</summary>
    [HttpGet]
    public Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? licenseStatus, [FromQuery] string? distributor,
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default) =>
        RunAsync(_ => movies.ListAsync(status, licenseStatus, distributor, search, page, size, ct));

    [HttpGet("{id:int}")]
    public Task<IActionResult> Get(int id, CancellationToken ct) => RunAsync(_ => movies.GetAsync(id, ct));

    [HttpPost]
    public Task<IActionResult> Create(ManagerMovieSaveInput input, CancellationToken ct) =>
        RunAsync(actor => movies.CreateAsync(actor, input, ct));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, ManagerMovieSaveInput input, CancellationToken ct) =>
        RunAsync(actor => movies.UpdateAsync(actor, id, input, ct));

    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => movies.DeleteAsync(actor, id, ct));

    /// <summary>Các suất sắp chiếu của phim, để hủy trước khi ngừng chiếu sớm.</summary>
    [HttpGet("{id:int}/showtimes")]
    public Task<IActionResult> Showtimes(int id, CancellationToken ct) =>
        RunAsync(_ => movies.UpcomingShowtimesAsync(id, ct));

    /// <summary>Ngừng chiếu sớm hoặc chiếu lại; Sắp chiếu / Đang chiếu tự tính theo ngày.</summary>
    [HttpPut("{id:int}/stopped")]
    public Task<IActionResult> SetStopped(int id, ManagerMovieStopInput input, CancellationToken ct) =>
        RunAsync(actor => movies.SetStoppedAsync(id, actor, input, ct));
}
