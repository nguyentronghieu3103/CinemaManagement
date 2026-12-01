using QRCoder;

namespace Cinema.WinForms.Controls;

internal static class QrBitmap
{
    internal static Bitmap Create(string payload, int pixelsPerModule)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);
        using var bytes = new MemoryStream(qr.GetGraphic(pixelsPerModule));
        using var source = Image.FromStream(bytes);
        return new Bitmap(source);
    }
}
