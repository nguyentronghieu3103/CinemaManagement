using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/pos/check-in")]
[Authorize(Policy = InternalAuth.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalCheckInController(PosCheckInService checkIn) : ControllerBase
{
    [HttpGet("sessions")]
    public Task<IReadOnlyList<PosCheckInSession>> Sessions(CancellationToken ct) => checkIn.GetSessionsAsync(ct);

    [HttpPost("sessions/{showtimeId:int}/check")]
    public async Task<ActionResult<PosTicketScanResult>> Check(int showtimeId, PosTicketScanRequest request,
        CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId))
            return Forbid();
        string? code = request.Code?.Trim();
        if (string.IsNullOrEmpty(code) || code.Length > 200)
            return Problem(statusCode: 400, detail: "Mã vé phải có từ 1 đến 200 ký tự.");

        var result = await checkIn.CheckAsync(showtimeId, employeeId, code, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("sessions/{showtimeId:int}/confirm/{verificationId:long}")]
    public Task<IActionResult> Confirm(int showtimeId, long verificationId, PosCheckInConfirmation input,
        CancellationToken ct) => RunAsync(async employeeId =>
            await checkIn.ConfirmAsync(showtimeId, employeeId, verificationId, input.TicketIds, ct));

    /// <summary>Trả vé bấm nhầm về "chưa vào".</summary>
    [HttpPost("sessions/{showtimeId:int}/undo")]
    public Task<IActionResult> Undo(int showtimeId, PosCheckInUndoRequest input, CancellationToken ct) =>
        RunAsync(async employeeId => await checkIn.UndoAsync(showtimeId, employeeId, input, ct));

    private async Task<IActionResult> RunAsync(Func<int, Task<object?>> action)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId))
            return Forbid();
        try
        {
            var result = await action(employeeId);
            return result is null ? NotFound() : Ok(result);
        }
        catch (PosPaymentException ex)
        {
            return Problem(statusCode: ex.Code.StartsWith("invalid_", StringComparison.Ordinal) ? 400 : 409, detail: ex.Message,
                extensions: new Dictionary<string, object?> { ["code"] = ex.Code });
        }
        catch (Exception ex) when (InternalPosController.IsWriteConflict(ex))
        {
            return Problem(statusCode: 503, detail: "Cổng đang xử lý. Vui lòng thử lại.",
                extensions: new Dictionary<string, object?> { ["code"] = "try_again" });
        }
    }

    [HttpGet("sessions/{showtimeId:int}/history")]
    public async Task<ActionResult<PosScanHistoryPage>> History(int showtimeId, CancellationToken ct,
        int page = 1, PosScanHistoryFilter filter = PosScanHistoryFilter.All, string? search = null)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int employeeId))
            return Forbid();
        var result = await checkIn.GetHistoryAsync(showtimeId, employeeId, page, filter, search?.Trim(), ct);
        return result is null ? NotFound() : Ok(result);
    }
}
