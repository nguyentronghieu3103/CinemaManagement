using Cinema.BLL.Services;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Nhật ký hoạt động (ai làm gì) và nhật ký lỗi của máy chủ.</summary>
[Route(ManagerRoutes.Prefix + "/logs")]
public sealed class ManagerLogsController(AuditLogService audit, ErrorLogStore errors) : ManagerApiControllerBase
{
    [HttpGet("audit")]
    public Task<IActionResult> Audit([FromQuery] string? action, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] string? user, [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default) =>
        RunAsync(_ => audit.ListAsync(action, from, to, user, page, size, ct));

    /// <summary>date (yyyy-MM-dd, giờ máy chủ) bỏ trống = các lỗi gần nhất kể từ lần khởi động server.</summary>
    [HttpGet("errors")]
    public Task<IActionResult> Errors([FromQuery] DateOnly? date, [FromQuery] string? level,
        [FromQuery] string? search, [FromQuery] int take = 200) =>
        RunAsync(_ => Task.FromResult(errors.Query(date, level, search, take)));
}
