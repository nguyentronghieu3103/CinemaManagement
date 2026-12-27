using System.Text.Json.Serialization;
using Cinema.BLL.Services;
using Cinema.Web.ApiControllers;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers;

[AllowAnonymous]
[Route("payments/vnpay")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class VnpayController(VnpaySandbox vnpay, PosCheckoutService checkout, WebPaymentService webPayments) : Controller
{
    [HttpGet("ipn")]
    public async Task<IActionResult> Ipn(CancellationToken ct)
    {
        var notification = vnpay.ReadNotification(Request.Query);
        if (notification is null)
            return Acknowledge("97");

        try
        {
            var webResult = await webPayments.ApplyNotificationAsync(notification, ct);
            return Acknowledge(webResult ?? await checkout.ApplyVnpayNotificationAsync(notification, ct));
        }
        catch (Exception ex) when (InternalPosController.IsWriteConflict(ex))
        {
            return Acknowledge("99");
        }
    }

    [HttpGet("return")]
    public async Task<IActionResult> Return(CancellationToken ct)
    {
        var notification = vnpay.ReadNotification(Request.Query);
        if (notification is not null && await webPayments.IsWebAttemptAsync(notification.AttemptId, ct))
        {
            ViewData["WebAttemptId"] = notification.AttemptId;
            return View("Return", "Đang kiểm tra trạng thái giao dịch.");
        }
        string message = notification switch
        {
            { Outcome: PosVnpayOutcome.Paid } => "VNPAY báo thanh toán thử thành công. Vui lòng chờ POS xác nhận để nhận vé.",
            { Outcome: PosVnpayOutcome.Failed } => "Giao dịch thử chưa thành công. Vui lòng kiểm tra lại tại quầy.",
            { Outcome: PosVnpayOutcome.Pending or PosVnpayOutcome.Review } => "Giao dịch đang được kiểm tra. Vui lòng chờ tại quầy.",
            _ => "Không xác minh được kết quả chuyển về từ VNPAY. Vui lòng kiểm tra lại tại quầy."
        };
        return View("Return", message);
    }

    private JsonResult Acknowledge(string code) => Json(new IpnResponse(code, code switch
    {
        "00" => "Confirm Success",
        "01" => "Order not found",
        "02" => "Order already confirmed",
        "04" => "Invalid amount",
        "97" => "Invalid signature",
        _ => "Unknown error"
    }));

    private sealed record IpnResponse(
        [property: JsonPropertyName("RspCode")] string Code,
        [property: JsonPropertyName("Message")] string Message);
}
