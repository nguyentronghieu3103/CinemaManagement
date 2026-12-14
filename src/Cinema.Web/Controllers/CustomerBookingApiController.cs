using System.Security.Claims;
using Cinema.BLL.Services;
using Cinema.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer/booking")]
public sealed class CustomerBookingApiController(CustomerBookingService bookingService) : ControllerBase
{
    [HttpGet("showtimes/{showtimeId:int}")]
    public async Task<IActionResult> GetShowtimeBookingData(int showtimeId, CancellationToken ct)
    {
        var data = await bookingService.GetBookingInitAsync(showtimeId, ct);
        if (data is null)
            return NotFound(new { message = "Suất chiếu không tồn tại hoặc đã đóng bán." });
        return Ok(data);
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("hold")]
    public async Task<IActionResult> HoldSeats([FromBody] CustomerHoldRequest req, CancellationToken ct)
    {
        if (!TryGetUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập để giữ ghế." });

        try
        {
            var result = await bookingService.HoldSeatsAsync(userId, req, ct);
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể giữ ghế." });

            return Ok(result.Data);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Ghế vừa được khách hàng khác thao tác đồng thời. Vui lòng chọn lại!" });
        }
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("release/{orderId:int}")]
    public async Task<IActionResult> ReleaseHold(int orderId, CancellationToken ct)
    {
        if (!TryGetUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập." });

        await bookingService.ReleaseHoldAsync(userId, orderId, ct);
        return Ok(new { ok = true });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm([FromBody] CustomerConfirmBookingRequest req, CancellationToken ct)
    {
        if (!TryGetUserId(out int userId))
            return Unauthorized(new { message = "Vui lòng đăng nhập để thanh toán." });

        try
        {
            var result = await bookingService.ConfirmBookingAsync(userId, req, ct);
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể hoàn tất đặt vé." });

            return Ok(result.Data);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Giao dịch gặp xung đột đồng thời. Vui lòng kiểm tra lại đơn vé!" });
        }
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
