using System.Net;
using System.Net.Mail;
using System.Text;

namespace Cinema.Web.Services;

public sealed class CustomerEmailOtpSender(IConfiguration configuration, IHostEnvironment environment)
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

    public async Task SendOtpAsync(string recipient, string otp, string purpose, CancellationToken cancellationToken)
    {
        var pickupDirectory = PickupDirectory;
        var sender = pickupDirectory is null ? configuration["Email:GmailAddress"]! : "no-reply@storylinecinema.local";
        bool isRegister = string.Equals(purpose, "register", StringComparison.OrdinalIgnoreCase);

        string subject = isRegister
            ? "Mã OTP xác thực đăng ký hội viên — Storyline Cinema"
            : "Mã OTP khôi phục mật khẩu — Storyline Cinema";

        string heading = isRegister
            ? "Xác thực Email đăng ký hội viên"
            : "Khôi phục mật khẩu tài khoản";

        string htmlBody = $"""
            <div style="font-family:'Segoe UI',Arial,sans-serif;max-width:480px;margin:0 auto;padding:24px;border:1px solid #e5e7eb;border-radius:16px;background:#ffffff;color:#111827;">
                <div style="font-size:13px;font-weight:700;letter-spacing:1.2px;color:#7c3aed;text-transform:uppercase;margin-bottom:8px;">STORYLINE CINEMA</div>
                <h2 style="margin:0 0 12px;font-size:20px;color:#111827;">{heading}</h2>
                <p style="margin:0 0 16px;font-size:14px;line-height:1.6;color:#4b5563;">
                    Sử dụng mã OTP 6 chữ số dưới đây để hoàn tất xác thực. Mã có hiệu lực trong <strong>5 phút</strong> và chỉ dùng một lần.
                </p>
                <div style="text-align:center;padding:18px;border-radius:12px;background:#f5f3ff;border:1px dashed #8b5cf6;margin-bottom:16px;">
                    <span style="font-size:32px;font-weight:800;letter-spacing:8px;color:#6d28d9;">{otp}</span>
                </div>
                <p style="margin:0;font-size:12px;color:#6b7280;">
                    Nếu bạn không yêu cầu mã này, vui lòng bỏ qua email này và không chia sẻ mã cho bất kỳ ai.
                </p>
            </div>
            """;

        using var message = new MailMessage(sender, recipient)
        {
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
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

    public async Task SendNewsletterWelcomeAsync(string recipient, CancellationToken cancellationToken)
    {
        var pickupDirectory = PickupDirectory;
        var sender = pickupDirectory is null ? configuration["Email:GmailAddress"]! : "no-reply@storylinecinema.local";

        string htmlBody = """
            <div style="font-family:'Segoe UI',Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;border:1px solid #e5e7eb;border-radius:16px;background:#ffffff;color:#111827;">
                <div style="font-size:13px;font-weight:700;letter-spacing:1.2px;color:#7c3aed;text-transform:uppercase;margin-bottom:8px;">STORYLINE CINEMA · BẢN TIN NGÂN HÀ</div>
                <h2 style="margin:0 0 12px;font-size:20px;color:#111827;">Chào mừng bạn đăng ký nhận ưu đãi!</h2>
                <p style="margin:0 0 16px;font-size:14px;line-height:1.6;color:#4b5563;">
                    Cảm ơn bạn đã đăng ký Bản Tin Ngân Hà. Dưới đây là <strong>3 mã ưu đãi thật</strong> bạn có thể áp dụng ngay tại Bước 3 Thanh toán trên website Storyline Cinema:
                </p>
                <div style="padding:14px 16px;border-radius:12px;background:#f5f3ff;border:1px dashed #8b5cf6;margin-bottom:16px;font-size:14px;line-height:1.8;">
                    <div>• <strong>NEWMEM50</strong> — Giảm <strong>30.000đ</strong> cho đơn đặt vé trực tuyến</div>
                    <div>• <strong>COUPLE110</strong> — Giảm <strong>25.000đ</strong> khi đặt từ 2 ghế hoặc kèm Combo</div>
                    <div>• <strong>U22GALAXY</strong> — Giảm <strong>20.000đ</strong> ưu đãi Học sinh – Sinh viên</div>
                </div>
                <p style="margin:0;font-size:12px;color:#6b7280;">
                    Storyline Cinema · 123 Điện Biên Phủ, Bình Thạnh, TP.HCM · Hotline 1900 8888
                </p>
            </div>
            """;

        using var message = new MailMessage(sender, recipient)
        {
            Subject = "Quà tặng mã giảm giá & Lịch chiếu mới — Storyline Cinema",
            Body = htmlBody,
            IsBodyHtml = true,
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
