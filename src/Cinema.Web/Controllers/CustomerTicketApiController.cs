using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer/tickets")]
public sealed class CustomerTicketApiController(CustomerTicketLookupService lookupService, VnpaySandbox vnpay) : ControllerBase
{
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup([FromQuery] string q = "", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { message = "Vui lòng nhập mã vé, mã đơn hàng hoặc số điện thoại để tra cứu." });
        var session = await HttpContext.AuthenticateAsync(CustomerAuth.Scheme);
        int? owner = session.Succeeded && int.TryParse(session.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : null;
        var ticket = await lookupService.LookupAsync(q, owner, ct);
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

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("add-combos")]
    public async Task<IActionResult> AddCombos([FromBody] CustomerAddComboRequest req, CancellationToken ct = default)
    {
        if (!TryGetCurrentUserId(out int actorId))
            return Unauthorized(new { message = "Vui lòng đăng nhập đúng tài khoản chủ vé để mua thêm combo." });

        try
        {
            var result = await lookupService.AddCombosToOrderAsync(req, actorId, vnpay.IsConfigured, ct);
            if (result.Payment is { } payment)
                return Accepted(new { checkoutUrl = vnpay.BuildCheckoutUrl(payment, HttpContext.Connection.RemoteIpAddress) });
            if (result.Forbidden)
                return StatusCode(StatusCodes.Status403Forbidden, new { message = result.Error });
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể mua thêm combo." });
            return Ok(result.Data);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Đơn vé đang được xử lý đồng thời. Vui lòng thử lại." });
        }
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("refund")]
    public async Task<IActionResult> RequestRefund([FromBody] CustomerRefundRequestDto req, CancellationToken ct = default)
    {
        if (!TryGetCurrentUserId(out int actorId))
            return Unauthorized(new { message = "Vui lòng đăng nhập đúng tài khoản chủ vé để gửi yêu cầu hoàn vé." });

        try
        {
            var result = await lookupService.RequestRefundAsync(req, actorId, ct);
            if (result.Forbidden)
                return StatusCode(StatusCodes.Status403Forbidden, new { message = result.Error });
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể gửi yêu cầu hoàn vé." });
            return Ok(result.Data);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Yêu cầu hoàn vé đang được xử lý. Vui lòng kiểm tra lại." });
        }
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("refund/{orderId:int}/withdraw")]
    public async Task<IActionResult> WithdrawRefund(int orderId, CancellationToken ct = default)
    {
        if (!TryGetCurrentUserId(out int actorId))
            return Unauthorized(new { message = "Vui lòng đăng nhập đúng tài khoản chủ vé để rút yêu cầu." });

        var result = await lookupService.WithdrawRefundAsync(orderId, actorId, ct);
        if (result.Forbidden)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = result.Error });
        return result.Ok && result.Data is not null ? Ok(result.Data) : BadRequest(new { message = result.Error });
    }

    private bool TryGetCurrentUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
