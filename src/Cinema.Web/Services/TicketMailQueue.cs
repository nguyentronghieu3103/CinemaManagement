using System.Net.Mail;
using System.Threading.Channels;
using Cinema.BLL.Services;
using QRCoder;

namespace Cinema.Web.Services;

/// <summary>Gửi email vé ở nền. Email lỗi chỉ ghi nhật ký, không ảnh hưởng việc bán vé hay hủy suất.</summary>
public sealed class TicketMailQueue(
    IServiceScopeFactory scopeFactory,
    CustomerEmailOtpSender sender,
    ILogger<TicketMailQueue> logger) : BackgroundService, ITicketMailQueue
{
    private sealed record Job(IReadOnlyCollection<int> OrderIds, string? CancelReason);

    private readonly Channel<Job> jobs = Channel.CreateBounded<Job>(new BoundedChannelOptions(1024) { SingleReader = true });

    public void TicketsIssued(int orderId) => Enqueue(new([orderId], null));

    public void ShowtimeCancelled(IReadOnlyCollection<int> orderIds, string reason)
    {
        if (orderIds.Count > 0)
            Enqueue(new(orderIds, reason));
    }

    private void Enqueue(Job job)
    {
        // Chưa cấu hình Gmail thì rạp không gửi email, việc bán vé vẫn chạy như thường.
        if (sender.IsConfigured && !jobs.Writer.TryWrite(job))
            logger.LogWarning("Ticket email queue is full; {Count} order(s) will not be emailed.", job.OrderIds.Count);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in jobs.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                foreach (var mail in await ComposeAsync(job, stoppingToken))
                    await SendAsync(mail, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Ticket email could not be prepared ({FailureType}).", ex.GetType().Name);
            }
        }
    }

    private async Task<IReadOnlyList<TicketMail>> ComposeAsync(Job job, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<TicketMailService>();
        if (job.CancelReason is { } reason)
            return await service.CancelledAsync(job.OrderIds, reason, ct);
        return await service.TicketsAsync(job.OrderIds.Single(), ct) is { } mail ? [mail] : [];
    }

    // Một địa chỉ lỗi không được chặn email của những khách còn lại.
    private async Task SendAsync(TicketMail mail, CancellationToken ct)
    {
        try
        {
            await sender.SendAsync(mail.Recipient, mail.Subject, mail.HtmlBody, mail.QrPayload is { } payload ? QrPng(payload) : null, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SmtpException ex)
        {
            logger.LogWarning("Ticket email delivery failed (SMTP status: {StatusCode}).", ex.StatusCode);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Ticket email delivery failed ({FailureType}).", ex.GetType().Name);
        }
    }

    private static byte[] QrPng(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);
        return qr.GetGraphic(8);
    }
}
