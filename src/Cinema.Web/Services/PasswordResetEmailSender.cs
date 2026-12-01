using System.Net;
using System.Net.Mail;
using System.Text;

namespace Cinema.Web.Services;

public sealed class PasswordResetEmailSender(IConfiguration configuration, IHostEnvironment environment)
{
    private string? PickupDirectory => environment.IsDevelopment() &&
        configuration["Email:PickupDirectory"] is { } path && Path.IsPathFullyQualified(path)
        ? path : null;

    private string? GmailAppPassword => configuration["Email:GmailAppPassword"] is { } password
        ? string.Concat(password.Where(character => !char.IsWhiteSpace(character)))
        : null;

    public bool IsConfigured => PickupDirectory is not null ||
        (MailAddress.TryCreate(configuration["Email:GmailAddress"], out _) &&
         GmailAppPassword is { Length: 16 });

    public async Task SendAsync(string recipient, string otp, CancellationToken cancellationToken)
    {
        var pickupDirectory = PickupDirectory;
        var sender = pickupDirectory is null ? configuration["Email:GmailAddress"]! : "no-reply@cinema.test";
        using var message = new MailMessage(sender, recipient)
        {
            Subject = "Mã đặt lại mật khẩu STORYLINE",
            Body = $"OTP: {otp}\r\n\r\nMã đặt lại mật khẩu có hiệu lực trong 10 phút.",
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };

        using var client = new SmtpClient("smtp.gmail.com", 587);
        if (pickupDirectory is not null)
        {
            Directory.CreateDirectory(pickupDirectory);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = pickupDirectory;
        }
        else
        {
            var appPassword = GmailAppPassword;
            if (appPassword is not { Length: 16 })
                throw new InvalidOperationException("Gmail app password is missing or invalid.");

            client.EnableSsl = true;
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(sender, appPassword);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await client.SendMailAsync(message, timeout.Token);
    }
}
