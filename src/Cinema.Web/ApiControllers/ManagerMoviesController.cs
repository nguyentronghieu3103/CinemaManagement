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

    /// <summary>Các suất sắp chiếu của phim, để Quản lý hủy trước khi ngừng chiếu sớm.</summary>
    [HttpGet("{id:int}/showtimes")]
    public Task<IActionResult> Showtimes(int id, CancellationToken ct) =>
        RunAsync(_ => movies.UpcomingShowtimesAsync(id, ct));

    /// <summary>Ngừng chiếu sớm hoặc chiếu lại; Sắp chiếu / Đang chiếu tự tính theo ngày.</summary>
    [HttpPut("{id:int}/stopped")]
    public Task<IActionResult> SetStopped(int id, ManagerMovieStopInput input, CancellationToken ct) =>
        RunAsync(actor => movies.SetStoppedAsync(id, actor, input, ct));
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
        RunAsync(actor => rooms.SaveSeatMapAsync(id, actor, input, ct));

    /// <summary>Hóa đơn bị ảnh hưởng nếu lưu sơ đồ này (ghế sắp khóa đã có người mua). Không ghi dữ liệu; dùng PUT để cần đúng quyền sửa như khi lưu.</summary>
    [HttpPut("{id:int}/seat-map/impact")]
    public Task<IActionResult> SeatLockImpact(int id, ManagerSeatMapInput input, CancellationToken ct) =>
        RunAsync(_ => rooms.LockImpactAsync(id, input, ct));
}
