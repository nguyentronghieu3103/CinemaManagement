using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.ApiControllers;

[ApiController, Authorize(Policy = InternalAuth.Policy, Roles = "Admin")]
[Route("api/internal/admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminConsoleController(AdminConsoleService service, ILogger<AdminConsoleController> logger) : ControllerBase
{
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private async Task<IActionResult> Run<T>(Func<Task<T>> action) { if (Actor == 0) return Unauthorized(); try { return Ok(await action()); } catch (BusinessRuleException x) { return Problem(statusCode:x.Status, detail:x.Message, extensions:new Dictionary<string,object?>{{"code",x.Code}}); } catch (Exception ex) { logger.LogError(ex, "Admin API {Path} lỗi không mong muốn", Request.Path.Value); return Problem(statusCode:500, detail:"Không thể xử lý yêu cầu. Hãy thử lại hoặc liên hệ quản trị viên.", extensions:new Dictionary<string,object?>{{"code","internal_error"}}); } }
    [HttpGet("accounts")] public Task<IActionResult> Accounts(string? search,string? role,bool? active,int page=1,int size=50,CancellationToken ct=default)=>Run(()=>service.AccountsAsync(search,role,active,page,size,ct));
    [HttpPost("accounts")] public Task<IActionResult> Create(AdminAccountInput input,CancellationToken ct)=>Run(()=>service.CreateAsync(Actor,input,ct));
    [HttpPut("accounts/{id:int}")] public Task<IActionResult> Update(int id,AdminAccountInput input,CancellationToken ct)=>Run(()=>service.UpdateAsync(Actor,id,input,ct));
    [HttpPut("accounts/{id:int}/status")] public Task<IActionResult> Status(int id,AdminAccountStatusInput input,CancellationToken ct)=>Run(()=>service.StatusAsync(Actor,id,input.IsActive,ct));
    [HttpGet("accounts/{id:int}/work")] public Task<IActionResult> Work(int id,CancellationToken ct)=>Run(()=>service.WorkAsync(id,ct));
    [HttpDelete("accounts/{id:int}")] public async Task<IActionResult> DeleteAccount(int id,CancellationToken ct){var r=await Run(async()=>{await service.DeleteAccountAsync(Actor,id,ct);return true;});return r is OkObjectResult?NoContent():r;}
    [HttpPost("accounts/{id:int}/reset-password")] public async Task<IActionResult> Reset(int id,AdminPasswordResetInput input,CancellationToken ct){var r=await Run(async()=>{await service.ResetPasswordAsync(Actor,id,input,ct);return true;});return r is OkObjectResult?NoContent():r;}
    [HttpGet("permissions/{role}")] public Task<IActionResult> Permissions(string role,CancellationToken ct)=>Run(()=>service.PermissionsAsync(role,ct));
    [HttpPut("permissions/{role}")] public async Task<IActionResult> PutPermissions(string role,AdminPermissionsInput input,CancellationToken ct){var r=await Run(async()=>{await service.ReplacePermissionsAsync(Actor,role,input,ct);return true;});return r is OkObjectResult?NoContent():r;}
    [HttpGet("settings")] public Task<IActionResult> Settings(CancellationToken ct)=>Run(()=>service.SettingsAsync(ct));
    [HttpPut("settings")] public Task<IActionResult> PutSettings(AdminCinemaSettings input,CancellationToken ct)=>Run(()=>service.UpdateSettingsAsync(Actor,input,ct));
    [HttpGet("audit")] public Task<IActionResult> Audit(string? action,DateOnly? from,DateOnly? to,string? user,int page=1,int size=50,CancellationToken ct=default)=>Run(()=>service.AuditAsync(action,from,to,user,page,size,ct));
}
