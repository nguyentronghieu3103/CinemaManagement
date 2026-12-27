using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace Cinema.Web.Controllers;

[ApiController]
[Route("api/customer/qr")]
public sealed class CustomerQrApiController : ControllerBase
{
    public sealed record QrRequest(string Payload);

    [HttpPost]
    [RequestSizeLimit(4096)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Render(QrRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Payload) || request.Payload.Length > 128)
            return BadRequest();

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(request.Payload, QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);
        return Ok(new { png = Convert.ToBase64String(qr.GetGraphic(6)) });
    }
}
