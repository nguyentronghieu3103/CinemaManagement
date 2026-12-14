using Cinema.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[Route(ManagerRoutes.Prefix + "/reports")]
public sealed class ManagerReportsController(ReportService reports) : ManagerApiControllerBase
{
    /// <summary>KPI hôm nay/tháng này, doanh thu 7 ngày và Top 5 phim.</summary>
    [HttpGet("dashboard")]
    public Task<IActionResult> Dashboard(CancellationToken ct) =>
        RunAsync(_ => reports.DashboardAsync(ct));

    /// <summary>KPI, tỷ trọng vé theo thể loại và Top 5 phim trong khoảng ngày được lọc.</summary>
    [HttpGet("summary")]
    public Task<IActionResult> Summary([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken ct) =>
        RunAsync(_ => reports.SummaryAsync(fromDate, toDate, ct));

    /// <summary>Dữ liệu báo cáo doanh thu theo ngày và theo phim để WinForms xuất Excel/PDF.</summary>
    [HttpGet("export")]
    public Task<IActionResult> Export([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken ct) =>
        RunAsync(_ => reports.RevenueAsync(fromDate, toDate, ct));
}
