using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[Route(ManagerRoutes.Prefix + "/movies")]
public sealed class ManagerMoviesController(MovieService movies) : ManagerApiControllerBase
{
    /// <summary>status: ComingSoon | NowShowing | Stopped (bỏ trống = tất cả).</summary>
    [HttpGet]
    public Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        RunAsync(_ => movies.ListAsync(status, search, page, size, ct));

    [HttpPut("{id:int}/status")]
    public Task<IActionResult> UpdateStatus(int id, ManagerMovieStatusInput input, CancellationToken ct) =>
        RunAsync(_ => movies.UpdateStatusAsync(id, input, ct));
}

[Route(ManagerRoutes.Prefix + "/auditoriums")]
public sealed class ManagerAuditoriumsController(AuditoriumService rooms) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) => RunAsync(_ => rooms.ListAsync(ct));

    [HttpGet("{id:int}/seat-map")]
    public Task<IActionResult> SeatMap(int id, CancellationToken ct) => RunAsync(_ => rooms.SeatMapAsync(id, ct));

    [HttpPut("{id:int}/seat-map")]
    public Task<IActionResult> SaveSeatMap(int id, ManagerSeatMapInput input, CancellationToken ct) =>
        RunAsync(_ => rooms.SaveSeatMapAsync(id, input, ct));
}
