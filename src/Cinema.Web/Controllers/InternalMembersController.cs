using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Shared.DTOs;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Cinema.Web.ApiControllers;

[ApiController]
[Route("api/internal/pos/members")]
[Authorize(Policy = InternalAuth.Policy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InternalMembersController(PosMemberService members) : ControllerBase
{
    [HttpGet]
    public Task<PosMemberPage> List(CancellationToken ct, string? search = null, string? tier = null,
        bool? active = null, int page = 1, int size = 8) => members.ListAsync(search, tier, active, page, size, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PosMemberProfile>> Get(int id, CancellationToken ct)
    {
        var result = await members.GetAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<PosMemberProfile>> Register(PosMemberRegistration request, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor))
            return Unauthorized();
        try
        {
            var result = await members.RegisterAsync(request, actor, ct);
            return CreatedAtAction(nameof(Get), new { id = result.MemberId }, result);
        }
        catch (PosMemberException ex)
        {
            return MemberProblem(ex.Code == "duplicate_member" ? 409 : 400, ex.Code, ex.Message);
        }
        catch (Exception ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return MemberProblem(409, "duplicate_member", "Thông tin đã có hồ sơ. Hãy tra cứu thành viên.");
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PosMemberProfile>> Edit(int id, PosMemberEdit request, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor))
            return Unauthorized();
        try
        {
            var result = await members.EditAsync(id, actor, request, ct);
            return result is null ? NotFound() : Ok(result);
        }
        catch (PosMemberException ex)
        {
            return MemberProblem(400, ex.Code, ex.Message);
        }
    }

    [HttpGet("{id:int}/activity")]
    public Task<PosMemberActivityPage> Activity(int id, CancellationToken ct, bool purchases = false, int page = 1) =>
        members.ActivityAsync(id, purchases, page, ct);

    private ObjectResult MemberProblem(int status, string code, string detail) =>
        Problem(statusCode: status, detail: detail, extensions: new Dictionary<string, object?> { ["code"] = code });
}
