using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer/tickets")]
public sealed class CustomerTicketApiController(CustomerTicketLookupService lookupService) : ControllerBase
{
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string q = "", CancellationToken ct = default)
    {
        var ticket = await lookupService.LookupAsync(q, ct);
        if (ticket is null)
            return NotFound(new { message = "Không tìm thấy vé khớp với mã vé hoặc số điện thoại này." });
        return Ok(ticket);
    }

    [HttpGet("combos")]
    public async Task<IActionResult> GetCombos(CancellationToken ct = default)
    {
        var combos = await lookupService.GetAvailableCombosAsync(ct);
        return Ok(combos);
    }

    [HttpPost("add-combos")]
    public async Task<IActionResult> AddCombos([FromBody] CustomerAddComboRequest req, CancellationToken ct = default)
    {
        int? actorId = await TryGetOptionalCustomerIdAsync();
        var result = await lookupService.AddCombosToOrderAsync(req, actorId, ct);
        if (!result.Ok || result.Data is null)
            return BadRequest(new { message = result.Error ?? "Không thể mua thêm combo." });
        return Ok(result.Data);
    }

    [HttpPost("refund")]
    public async Task<IActionResult> RequestRefund([FromBody] CustomerRefundRequestDto req, CancellationToken ct = default)
    {
        int? actorId = await TryGetOptionalCustomerIdAsync();
        var result = await lookupService.RequestRefundAsync(req, actorId, ct);
        if (!result.Ok || result.Data is null)
            return BadRequest(new { message = result.Error ?? "Không thể gửi yêu cầu hoàn vé." });
        return Ok(result.Data);
    }

    private async Task<int?> TryGetOptionalCustomerIdAsync()
    {
        var auth = await HttpContext.AuthenticateAsync(CustomerAuth.Scheme);
        if (auth.Succeeded && int.TryParse(auth.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out int id))
            return id;
        return null;
    }
}
