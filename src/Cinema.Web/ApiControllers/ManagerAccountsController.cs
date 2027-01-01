using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

/// <summary>Tài khoản nội bộ và tài khoản web của khách.</summary>
[Route(ManagerRoutes.Prefix + "/accounts")]
public sealed class ManagerAccountsController(AccountService accounts) : ManagerApiControllerBase
{
    [HttpGet]
    public Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? role, [FromQuery] bool? active,
        [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default) =>
        RunAsync(_ => accounts.ListAsync(search, role, active, page, size, ct));

    [HttpPost]
    public Task<IActionResult> Create(ManagerAccountInput input, CancellationToken ct) =>
        RunAsync(actor => accounts.CreateAsync(actor, input, ct));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, ManagerAccountInput input, CancellationToken ct) =>
        RunAsync(actor => accounts.UpdateAsync(actor, id, input, ct));

    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) =>
        RunNoContentAsync(actor => accounts.DeleteAsync(actor, id, ct));

    /// <summary>Ca và đơn còn dở của nhân viên, để cảnh báo trước khi khóa tài khoản.</summary>
    [HttpGet("{id:int}/work")]
    public Task<IActionResult> Work(int id, CancellationToken ct) => RunAsync(_ => accounts.WorkAsync(id, ct));

    [HttpPut("{id:int}/status")]
    public Task<IActionResult> SetStatus(int id, ManagerAccountStatusInput input, CancellationToken ct) =>
        RunAsync(actor => accounts.SetActiveAsync(actor, id, input.IsActive, ct));

    [HttpPost("{id:int}/reset-password")]
    public Task<IActionResult> ResetPassword(int id, ManagerPasswordResetInput input, CancellationToken ct) =>
        RunNoContentAsync(actor => accounts.ResetPasswordAsync(actor, id, input, ct));
}
