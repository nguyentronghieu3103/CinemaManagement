using System.Net.Mail;
using System.Threading.Channels;
using Cinema.BLL.Services;

namespace Cinema.Web.Services;

public sealed class InternalPasswordResetQueue(
    IServiceScopeFactory scopeFactory,
    PasswordResetEmailSender sender,
    ILogger<InternalPasswordResetQueue> logger) : BackgroundService
{
    private readonly Channel<string> requests = Channel.CreateBounded<string>(
        new BoundedChannelOptions(128) { SingleReader = true });

    public bool TryEnqueue(string email) => requests.Writer.TryWrite(email);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (string email in requests.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<InternalPasswordResetService>();
                if (await service.IssueAsync(email, stoppingToken) is { } delivery)
                    await sender.SendAsync(delivery.Recipient, delivery.Otp, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (SmtpException ex)
            {
                logger.LogWarning("Password reset email delivery failed (SMTP status: {StatusCode}).", ex.StatusCode);
            }
            catch (Exception ex)
            {
                logger.LogWarning("Password reset request could not be processed ({FailureType}).", ex.GetType().Name);
            }
        }
    }
}
