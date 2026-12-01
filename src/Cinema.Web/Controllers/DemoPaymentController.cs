using Cinema.BLL.Services;
using Cinema.Web.ApiControllers;
using Cinema.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Web.Controllers;

[Route("demo/pay")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DemoPaymentController(PosCheckoutService checkout, PosDemoQrOptions options) : Controller
{
    [HttpGet("{attemptId:guid}")]
    public Task<IActionResult> Index(Guid attemptId, CancellationToken ct) =>
        ShowAsync(attemptId, confirm: false, ct);

    [HttpPost("{attemptId:guid}/confirm")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Confirm(Guid attemptId, CancellationToken ct) =>
        ShowAsync(attemptId, confirm: true, ct);

    private async Task<IActionResult> ShowAsync(Guid attemptId, bool confirm, CancellationToken ct)
    {
        if (!options.Enabled)
            return NotFound();

        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["X-Frame-Options"] = "DENY";
        try
        {
            var payment = confirm
                ? await checkout.ConfirmDemoAsync(attemptId, ct)
                : await checkout.ReadDemoAsync(attemptId, ct);

            return payment is null ? NotFound() : View("Index", payment);
        }
        catch (PosPaymentException ex)
        {
            Response.StatusCode = StatusCodes.Status409Conflict;
            return View("Index", new PosDemoCheckout(attemptId, "", 0, "Rejected", ex.Message));
        }
        catch (Exception ex) when (InternalPosController.IsWriteConflict(ex))
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View("Index", new PosDemoCheckout(attemptId, "", 0, "Rejected",
                "Máy chủ đang xử lý đơn. Hãy quét lại mã để xem kết quả hoặc thử lại."));
        }
    }
}
