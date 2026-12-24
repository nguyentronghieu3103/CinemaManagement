using System.Diagnostics;
using System.Runtime.InteropServices;
using FlashCap;
using ZXing;
using ZXing.Windows.Compatibility;

namespace Cinema.WinForms.Features.TicketCheckIn;

/// <param name="recentCode">Mã vừa kiểm tra. Khách thường chưa kịp cất vé, nên bỏ qua mã này cho đến khi nó rời camera.</param>
internal sealed class TicketQrCamera(string? recentCode) : IDisposable
{
    private static readonly TimeSpan RecentCodeGap = TimeSpan.FromSeconds(2);
    private readonly Lock frameLock = new();
    private readonly BarcodeReader reader = new()
    {
        AutoRotate = true,
        Options = { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true }
    };

    private (Bitmap Preview, string? Code, bool Repeated)? pendingFrame;
    private long lastFrameAt;
    private long recentCodeSeenAt;
    private bool foundCode;
    private bool disposed;

    internal async Task CaptureAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Exception? lastFailure = null;
        var devices = new CaptureDevices().EnumerateDescriptors()
            .Where(device => device.DeviceType is DeviceTypes.DirectShow or DeviceTypes.MediaFoundation);
        foreach (var descriptor in devices)
        {
            ct.ThrowIfCancellationRequested();
            var format = descriptor.Characteristics.Where(format => format.PixelFormat != PixelFormats.Unknown)
                .OrderBy(format => Math.Abs(format.Width - 640) + Math.Abs(format.Height - 480))
                .ThenByDescending(format => (double)format.FramesPerSecond)
                .FirstOrDefault();
            if (format is null)
                continue;

            bool started = false;
            try
            {
                await using var device = await descriptor.OpenAsync(format, TranscodeFormats.Auto,
                    isScattering: false, maxQueuingFrames: 1, scope => ReadFrame(scope, ct), ct: ct);
                await device.StartAsync(ct);
                started = true;
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            }
            catch (Exception ex) when (!started && !ct.IsCancellationRequested)
            {
                lastFailure = ex;
            }
        }

        ct.ThrowIfCancellationRequested();
        throw new InvalidOperationException("No available webcam.", lastFailure);
    }

    private void ReadFrame(PixelBufferScope scope, CancellationToken ct)
    {
        long now = Stopwatch.GetTimestamp();
        if (ct.IsCancellationRequested || foundCode || Stopwatch.GetElapsedTime(lastFrameAt, now).TotalMilliseconds < 100)
            return;

        lastFrameAt = now;
        try
        {
            using var stream = new MemoryStream(scope.Buffer.ExtractImage(), writable: false);
            using var image = (Bitmap)Image.FromStream(stream);
            string? code = Decode(image);
            bool repeated = IsRecent(code, now);
            if (repeated)
                code = null;
            var preview = new Bitmap(image);
            lock (frameLock)
            {
                if (disposed || ct.IsCancellationRequested)
                {
                    preview.Dispose();
                    return;
                }

                pendingFrame?.Preview.Dispose();
                pendingFrame = (preview, code, repeated);
                foundCode = code is not null;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException)
        {
            // Drivers can emit an incomplete frame while the camera starts.
        }
    }

    private bool IsRecent(string? code, long now)
    {
        if (recentCodeSeenAt == 0)
            recentCodeSeenAt = now;
        if (code is null || code != recentCode || Stopwatch.GetElapsedTime(recentCodeSeenAt, now) > RecentCodeGap)
            return false;
        recentCodeSeenAt = now;
        return true;
    }

    private string? Decode(Bitmap image)
    {
        string? code = reader.Decode(image)?.Text?.Trim();
        return string.IsNullOrEmpty(code) ? null : code;
    }

    // Ownership of the preview passes to the UI when it takes the frame.
    internal (Bitmap Preview, string? Code, bool Repeated)? TakeFrame()
    {
        lock (frameLock)
        {
            var frame = pendingFrame;
            pendingFrame = null;
            return frame;
        }
    }

    public void Dispose()
    {
        lock (frameLock)
        {
            disposed = true;
            pendingFrame?.Preview.Dispose();
            pendingFrame = null;
        }
    }
}
