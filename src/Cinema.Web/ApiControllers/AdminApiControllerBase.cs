using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>
/// Nền chung cho API của Admin (api/internal/admin/...): chỉ role Admin, lỗi nghiệp vụ trả ProblemDetails có "code"
/// để WinForms hiện đúng thông báo, lỗi bất ngờ được ghi vào nhật ký lỗi.
/// </summary>
[ApiController]
[Authorize(Policy = InternalAuth.Policy, Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class AdminApiControllerBase : ControllerBase
{
    public const string Prefix = "api/internal/admin";

    protected async Task<IActionResult> RunAsync<T>(Func<int, Task<T>> action)
    {
        if (!TryGetActor(out int actor))
            return Unauthorized();
        try
        {
            return Ok(await action(actor));
        }
        catch (Exception ex)
        {
            return Failure(ex);
        }
    }

    protected async Task<IActionResult> RunNoContentAsync(Func<int, Task> action)
    {
        if (!TryGetActor(out int actor))
            return Unauthorized();
        try
        {
            await action(actor);
            return NoContent();
        }
        catch (Exception ex)
        {
            return Failure(ex);
        }
    }

    private bool TryGetActor(out int actor) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actor) && actor > 0;

    private IActionResult Failure(Exception ex)
    {
        if (ex is ShowtimesBlockingException blocked)
            return Problem(statusCode: blocked.Status, detail: blocked.Message, extensions: new Dictionary<string, object?>
                { ["code"] = blocked.Code, ["showtimes"] = blocked.Showtimes });
        if (ex is BusinessRuleException rule)
        {
            if (rule.Status >= 500)
                Logger.LogError(ex, "Admin API {Path}: {Code}", Request.Path.Value, rule.Code);
            return ProblemResult(rule.Status, rule.Code, rule.Message);
        }
        if (InternalPosController.IsWriteConflict(ex))
            return ProblemResult(StatusCodes.Status409Conflict, "data_changed",
                "Dữ liệu vừa được người khác thay đổi. Hãy tải lại rồi thử lại.");
        if (ex is OperationCanceledException && HttpContext.RequestAborted.IsCancellationRequested)
            return ProblemResult(499, "cancelled", "Yêu cầu đã bị hủy.");

        Logger.LogError(ex, "Admin API {Path} lỗi không mong muốn", Request.Path.Value);
        return ProblemResult(StatusCodes.Status500InternalServerError, "internal_error",
            "Không thể xử lý yêu cầu. Chi tiết đã được ghi vào Nhật ký lỗi.");
    }

    private ILogger Logger => HttpContext.RequestServices.GetRequiredService<ILogger<AdminApiControllerBase>>();

    private ObjectResult ProblemResult(int status, string code, string detail) =>
        Problem(statusCode: status, detail: detail, extensions: new Dictionary<string, object?> { ["code"] = code });
}
