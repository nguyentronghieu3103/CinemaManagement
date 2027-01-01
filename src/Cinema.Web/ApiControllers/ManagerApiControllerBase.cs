using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

public static class ManagerRoutes
{
    /// <summary>Cookie đăng nhập WinForms chỉ được gửi cho tiền tố /api/internal (xem Program.cs).</summary>
    public const string Prefix = "api/internal/manager";
}

/// <summary>
/// Nền chung cho API của Quản lý: chỉ vai trò Quản lý, lỗi nghiệp vụ trả ProblemDetails có "code" để WinForms hiện đúng
/// thông báo, lỗi bất ngờ được ghi vào nhật ký lỗi.
/// </summary>
[ApiController]
[Authorize(Policy = InternalAuth.Policy, Roles = "Manager")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class ManagerApiControllerBase : ControllerBase
{
    protected Task<IActionResult> RunAsync<T>(Func<int, Task<T>> action) =>
        ExecuteAsync(async actor => Ok(await action(actor)));

    protected Task<IActionResult> RunNoContentAsync(Func<int, Task> action) =>
        ExecuteAsync(async actor =>
        {
            await action(actor);
            return NoContent();
        });

    private async Task<IActionResult> ExecuteAsync(Func<int, Task<IActionResult>> action)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor) || actor <= 0)
            return Unauthorized();
        try
        {
            return await action(actor);
        }
        catch (Exception ex)
        {
            return Failure(ex);
        }
    }

    private ObjectResult Failure(Exception ex)
    {
        if (ex is BusinessRuleException rule)
        {
            if (rule.Status >= 500)
                Logger.LogError(ex, "API Quản lý {Path}: {Code}", Request.Path.Value, rule.Code);
            return ProblemResult(rule.Status, rule.Code, rule.Message, (rule as ShowtimesBlockingException)?.Showtimes);
        }
        if (InternalPosController.IsWriteConflict(ex))
            return ProblemResult(StatusCodes.Status409Conflict, "data_changed",
                "Dữ liệu vừa được người khác thay đổi. Hãy tải lại rồi thử lại.");
        if (ex is OperationCanceledException && HttpContext.RequestAborted.IsCancellationRequested)
            return ProblemResult(StatusCodes.Status499ClientClosedRequest, "cancelled", "Yêu cầu đã bị hủy.");

        Logger.LogError(ex, "API Quản lý {Path} lỗi không mong muốn", Request.Path.Value);
        return ProblemResult(StatusCodes.Status500InternalServerError, "internal_error",
            "Không thể xử lý yêu cầu. Chi tiết đã được ghi vào Nhật ký lỗi.");
    }

    private ILogger Logger => HttpContext.RequestServices.GetRequiredService<ILogger<ManagerApiControllerBase>>();

    private ObjectResult ProblemResult(int status, string code, string detail, object? showtimes = null)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        if (showtimes is not null)
            extensions["showtimes"] = showtimes;
        return Problem(statusCode: status, detail: detail, extensions: extensions);
    }
}
