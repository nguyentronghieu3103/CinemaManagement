using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Phòng chiếu và sơ đồ ghế.</summary>
[Route(ManagerRoutes.Prefix + "/auditoriums")]
public sealed class ManagerAuditoriumsController(AuditoriumService rooms) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) => RunAsync(_ => rooms.ListAsync(ct));

    [HttpGet("next-code")]
    public Task<IActionResult> NextCode(CancellationToken ct) =>
        RunAsync(async _ => new { Code = await rooms.NextCodeAsync(ct) });

    [HttpPost]
    public Task<IActionResult> Create(ManagerAuditoriumInput input, CancellationToken ct) =>
        RunAsync(actor => rooms.CreateAsync(actor, input, ct));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, ManagerAuditoriumUpdateInput input, CancellationToken ct) =>
        RunAsync(actor => rooms.UpdateAsync(actor, id, input, ct));

    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => rooms.DeleteAsync(actor, id, ct));

    [HttpGet("{id:int}/seat-map")]
    public Task<IActionResult> SeatMap(int id, CancellationToken ct) => RunAsync(_ => rooms.SeatMapAsync(id, ct));

    [HttpPut("{id:int}/seat-map")]
    public Task<IActionResult> SaveSeatMap(int id, ManagerSeatMapInput input, CancellationToken ct) =>
        RunAsync(actor => rooms.SaveSeatMapAsync(id, actor, input, ct));

    /// <summary>Hóa đơn bị ảnh hưởng nếu lưu sơ đồ này (ghế sắp khóa đã có người mua). Không ghi dữ liệu.</summary>
    [HttpPut("{id:int}/seat-map/impact")]
    public Task<IActionResult> SeatLockImpact(int id, ManagerSeatMapInput input, CancellationToken ct) =>
        RunAsync(_ => rooms.LockImpactAsync(id, input, ct));
}
