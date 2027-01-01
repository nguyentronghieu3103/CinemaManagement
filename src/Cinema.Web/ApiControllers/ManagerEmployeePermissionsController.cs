using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Bảng quyền của vai trò Nhân viên. Quản lý luôn có toàn quyền.</summary>
[Route(ManagerRoutes.Prefix + "/employee-permissions")]
public sealed class ManagerEmployeePermissionsController(EmployeePermissionService permissions) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> Get(CancellationToken ct) => RunAsync(_ => permissions.GetAsync(ct));

    [HttpPut]
    public Task<IActionResult> Replace(EmployeePermissionsInput input, CancellationToken ct) =>
        RunNoContentAsync(actor => permissions.ReplaceAsync(actor, input, ct));
}
