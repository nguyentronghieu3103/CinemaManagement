using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/pos/shifts")]
[Authorize(Policy = InternalAuth.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalShiftsController(PosShiftService shifts, ShiftOptionsService options) : ControllerBase
{
    /// <summary>Ca làm mẫu và quầy bán để chọn khi mở ca. Quản lý thấy cả mục đang tắt.</summary>
    [HttpGet("options")]
    public Task<IActionResult> Options(CancellationToken ct) =>
        RunAsync(async _ => await options.OptionsAsync(User.IsInRole("Manager") || User.IsInRole("Admin"), ct));

    [HttpPut("options")]
    [Authorize(Roles = "Manager,Admin")]
    public Task<IActionResult> SaveOptions(PosShiftOptions input, CancellationToken ct) =>
        RunAsync(async _ => await options.SaveAsync(input, ct));

    [HttpGet("my")]
    [Authorize(Roles = "Employee")]
    public Task<IActionResult> Overview(CancellationToken ct) =>
        RunAsync(async actor => await shifts.OverviewAsync(actor, ct));

    [HttpPost("open")]
    [Authorize(Roles = "Employee")]
    public Task<IActionResult> Open(PosOpenShift input, CancellationToken ct) =>
        RunAsync(async actor => await shifts.OpenAsync(actor, input, ct));

    [HttpGet("{id:int}/handover")]
    [Authorize(Roles = "Employee")]
    public Task<IActionResult> Handover(int id, CancellationToken ct) =>
        RunAsync(async actor => await shifts.DetailAsync(id, actor, ct));

    [HttpPost("{id:int}/handover")]
    [Authorize(Roles = "Employee")]
    public Task<IActionResult> SubmitHandover(int id, PosShiftHandover input, CancellationToken ct) =>
        RunAsync(async actor => await shifts.HandoverAsync(id, actor, input, ct));

    [HttpPost("{id:int}/opening-cash")]
    [Authorize(Roles = "Employee")]
    public Task<IActionResult> UpdateOpeningCash(int id, PosOpeningCash input, CancellationToken ct) =>
        RunAsync(async actor => await shifts.UpdateOpeningCashAsync(id, actor, input, ct));

    [HttpGet("reviews")]
    [Authorize(Roles = "Manager,Admin")]
    public Task<IActionResult> ReviewQueue(CancellationToken ct) =>
        RunAsync(async _ => await shifts.ReviewQueueAsync(ct));

    [HttpGet("{id:int}/review")]
    [Authorize(Roles = "Manager,Admin")]
    public Task<IActionResult> ReviewDetail(int id, CancellationToken ct) =>
        RunAsync(async _ => await shifts.ReviewDetailAsync(id, ct));

    [HttpPost("{id:int}/review")]
    [Authorize(Roles = "Manager,Admin")]
    public Task<IActionResult> Review(int id, PosShiftReview input, CancellationToken ct) =>
        RunAsync(async actor => await shifts.ReviewAsync(id, actor, input, ct));

    /// <summary>Quản lý đếm tiền và đóng ca thay nhân viên quên bàn giao.</summary>
    [HttpPost("{id:int}/close-on-behalf")]
    [Authorize(Roles = "Manager,Admin")]
    public Task<IActionResult> CloseOnBehalf(int id, PosShiftCloseOnBehalf input, CancellationToken ct) =>
        RunAsync(async actor => await shifts.CloseOnBehalfAsync(id, actor, input, ct));

    private async Task<IActionResult> RunAsync(Func<int, Task<object>> action)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor))
            return Unauthorized();
        try
        {
            return Ok(await action(actor));
        }
        catch (PosPaymentException ex)
        {
            int status = ex.Code switch
            {
                "shift_not_found" => 404,
                "invalid_shift" or "invalid_counts" or "closing_note_required" or "review_note_required" or "shift_note_too_long" => 400,
                "own_shift_review" => 403,
                _ => 409
            };
            return Problem(statusCode: status, detail: ex.Message,
                extensions: new Dictionary<string, object?> { ["code"] = ex.Code });
        }
        catch (Exception ex) when (InternalPosController.IsWriteConflict(ex))
        {
            return Problem(statusCode: 409, detail: "Dữ liệu ca vừa thay đổi. Hãy tải lại rồi thử lại.",
                extensions: new Dictionary<string, object?> { ["code"] = "shift_changed" });
        }
    }
}
