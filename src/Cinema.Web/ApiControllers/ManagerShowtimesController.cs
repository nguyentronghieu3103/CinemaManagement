using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[Route(ManagerRoutes.Prefix + "/showtimes")]
public sealed class ManagerShowtimesController(ShowtimeService showtimes) : ManagerApiControllerBase
{
    /// <summary>Danh sách suất trong một ngày (giờ Việt Nam) kèm giá đang áp dụng.</summary>
    [HttpGet]
    public Task<IActionResult> List([FromQuery] DateOnly date, CancellationToken ct) =>
        RunAsync(_ => showtimes.ListAsync(date, ct));

    /// <summary>Phim đã cấp phép và phòng đang hoạt động để chọn khi tạo suất.</summary>
    [HttpGet("options")]
    public Task<IActionResult> Options(CancellationToken ct) => RunAsync(_ => showtimes.OptionsAsync(ct));

    /// <summary>Tạo suất (trạng thái Chưa mở bán), chống trùng giờ + 20 phút dọn phòng, sinh ghế theo suất.</summary>
    [HttpPost]
    public Task<IActionResult> Create(ManagerShowtimeInput input, CancellationToken ct) =>
        RunAsync(actor => showtimes.CreateAsync(actor, input, ct));

    [HttpPut("{id:int}/pricing")]
    public Task<IActionResult> Pricing(int id, ManagerPricingInput input, CancellationToken ct) =>
        RunAsync(actor => showtimes.UpdatePricingAsync(id, actor, input, ct));

    /// <summary>Mở bán / dừng bán / hủy suất.</summary>
    [HttpPut("{id:int}/status")]
    public Task<IActionResult> Status(int id, ManagerShowtimeStatusInput input, CancellationToken ct) =>
        RunAsync(actor => showtimes.UpdateStatusAsync(id, actor, input, ct));
}
