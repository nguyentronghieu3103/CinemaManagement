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
[Route("api/customer/booking")]
public sealed class CustomerBookingApiController(CustomerBookingService bookingService, WebPaymentService payments,
    VnpaySandbox vnpay) : ControllerBase
{
    [HttpGet("showtimes/{showtimeId:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetShowtimeBookingData(int showtimeId, CancellationToken ct)
    {
        var session = await HttpContext.AuthenticateAsync(CustomerAuth.Scheme);
        int? userId = session.Succeeded && int.TryParse(session.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : null;
        var data = await bookingService.GetBookingInitAsync(showtimeId, userId, ct);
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
            var result = await bookingService.ConfirmBookingAsync(userId, req, vnpay.IsConfigured, false, ct);
            if (result.Payment is { } payment)
                return Accepted(new { checkoutUrl = vnpay.BuildCheckoutUrl(payment, HttpContext.Connection.RemoteIpAddress) });
            if (!result.Ok || result.Data is null)
                return BadRequest(new { message = result.Error ?? "Không thể hoàn tất đặt vé." });

            return Ok(result.Data);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "Giao dịch gặp xung đột đồng thời. Vui lòng kiểm tra lại đơn vé!" });
        }
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("quote")]
    public async Task<IActionResult> Quote(CustomerConfirmBookingRequest req, CancellationToken ct)
    {
        if (!TryGetUserId(out int id))
            return Unauthorized();
        var result = await bookingService.ConfirmBookingAsync(id, req, false, true, ct);
        return result.Ok ? Ok(new { total = result.QuotedTotal, discount = result.QuotedDiscount })
            : BadRequest(new { message = result.Error });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpGet("payment/{attemptId:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PaymentStatus(Guid attemptId, CancellationToken ct)
    {
        if (!TryGetUserId(out int id))
            return Unauthorized();
        var status = await payments.StatusAsync(attemptId, id, ct);
        return status is null ? NotFound() : Ok(status);
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpGet("pending")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PendingPayments(CancellationToken ct) =>
        TryGetUserId(out int id) ? Ok(await payments.PendingAsync(id, ct)) : Unauthorized();

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("payment/{attemptId:guid}/resume")]
    public async Task<IActionResult> ResumePayment(Guid attemptId, CancellationToken ct)
    {
        if (!TryGetUserId(out int id))
            return Unauthorized();
        if (!vnpay.IsConfigured)
            return BadRequest(new { message = "Thanh toán trực tuyến cần cổng VNPAY được cấu hình." });
        return await payments.ResumeAsync(attemptId, id, ct) is { } payment
            ? Accepted(new { checkoutUrl = vnpay.BuildCheckoutUrl(payment, HttpContext.Connection.RemoteIpAddress) })
            : BadRequest(new { message = "Đơn này không còn trả tiếp được." });
    }

    [Authorize(Policy = CustomerAuth.Policy)]
    [HttpPost("payment/{attemptId:guid}/cancel")]
    public async Task<IActionResult> CancelPayment(Guid attemptId, CancellationToken ct)
    {
        if (!TryGetUserId(out int id))
            return Unauthorized();
        return await payments.CancelAsync(attemptId, id, ct)
            ? Ok(new { ok = true })
            : BadRequest(new { message = "Đơn đã có kết quả hoặc đã hết giờ giữ, không hủy được nữa." });
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
