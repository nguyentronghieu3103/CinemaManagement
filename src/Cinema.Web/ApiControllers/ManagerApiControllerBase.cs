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
/// Nền chung cho API của Quản lý. Đường dẫn bắt đầu bằng api/internal vì cookie đăng nhập
/// của WinForms chỉ được gửi cho tiền tố này (xem Program.cs, Cookie.Path = "/api/internal").
/// </summary>
[ApiController]
[Authorize(Policy = InternalAuth.Policy)]
[Authorize(Roles = "Manager,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class ManagerApiControllerBase : ControllerBase
{
    protected async Task<IActionResult> RunAsync<T>(Func<int, Task<T>> action)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor))
            return Unauthorized();

        try
        {
            return Ok(await action(actor));
        }
        catch (BusinessRuleException ex)
        {
            return ProblemResult(ex.Status, ex.Code, ex.Message);
        }
        catch (Exception ex) when (InternalPosController.IsWriteConflict(ex))
        {
            return ProblemResult(StatusCodes.Status409Conflict, "data_changed",
                "Dữ liệu vừa được người khác thay đổi. Hãy tải lại rồi thử lại.");
        }
    }

    private ObjectResult ProblemResult(int status, string code, string detail) =>
        Problem(statusCode: status, detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
