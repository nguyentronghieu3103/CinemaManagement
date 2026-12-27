using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[Route(ManagerRoutes.Prefix + "/members")]
public sealed class ManagerMembersController(MembershipService members) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? tier,
        [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default) =>
        RunAsync(_ => members.ListAsync(search, tier, page, size, ct));

    /// <summary>Hồ sơ điểm và lịch sử biến động điểm (100 dòng gần nhất).</summary>
    [HttpGet("{id:int}")]
    public Task<IActionResult> Detail(int id, CancellationToken ct) => RunAsync(_ => members.DetailAsync(id, ct));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Edit(int id, ManagerMemberEdit input, CancellationToken ct) =>
        RunAsync(actor => members.EditAsync(actor, id, input, ct));

    [HttpPut("{id:int}/reactivate")]
    public Task<IActionResult> Reactivate(int id, CancellationToken ct) =>
        RunAsync(actor => members.ReactivateAsync(actor, id, ct));

    [HttpGet("loyalty-rules")]
    public Task<IActionResult> Rules() => RunAsync(_ => Task.FromResult(members.Rules()));

    /// <summary>
    /// Chưa hỗ trợ lưu: CSDL hiện chưa có bảng cấu hình điểm, còn tỷ lệ tích điểm là hằng số dùng chung với POS.
    /// Trả 501 thay vì giả vờ đã lưu.
    /// </summary>
    [HttpPut("loyalty-rules")]
    public IActionResult UpdateRules() => Problem(statusCode: StatusCodes.Status501NotImplemented,
        detail: "Chưa thể lưu quy tắc tích điểm vì CSDL chưa có bảng cấu hình điểm. " +
                "Số điểm đổi vé đang đọc từ mục Loyalty trong appsettings.json.",
        extensions: new Dictionary<string, object?> { ["code"] = "loyalty_rules_readonly" });

    [HttpPost("redeem")]
    public Task<IActionResult> Redeem(ManagerRedeemInput input, CancellationToken ct) =>
        RunAsync(actor => members.RedeemAsync(actor, input, ct));
}
