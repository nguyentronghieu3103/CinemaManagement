using System.Net.Mail;
using Cinema.DAL.Data;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Services;

/// <summary>
/// Trạng thái kết nối của hệ thống cho màn hình "Hệ thống &amp; API". Chỉ cho biết đã cấu hình hay chưa,
/// không bao giờ trả khóa bí mật về client. Khóa được khai báo trong appsettings / user-secrets của Cinema.Web.
/// </summary>
public sealed class AdminSystemStatusService(CinemaDbContext db, IConfiguration configuration, IWebHostEnvironment environment)
{
    public async Task<AdminSystemStatus> CheckAsync(CancellationToken ct)
    {
        var items = new List<AdminIntegrationStatus>();
        string? databaseName = null;
        string? server = null;
        try
        {
            var connection = db.Database.GetDbConnection();
            databaseName = connection.Database;
            server = connection.DataSource;
            bool ok = await db.Database.CanConnectAsync(ct);
            items.Add(new("database", "CSDL (ConnectionString)", ok ? "Ok" : "Error",
                ok ? $"Kết nối được {server} / {databaseName}." : $"Không kết nối được {server} / {databaseName}."));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            items.Add(new("database", "CSDL (ConnectionString)", "Error", "Không kết nối được SQL Server: " + ex.Message));
        }

        items.Add(Configured("gemini", "API Chatbot AI (Gemini)", Has("Gemini:ApiKey"),
            $"Đã có khóa API, model {configuration["Gemini:Model"] ?? "mặc định"}.", "Thiếu Gemini:ApiKey."));
        items.Add(Email());
        items.Add(Configured("vnpay", "Thanh toán VNPay (sandbox)", Has("Vnpay:TmnCode") && Has("Vnpay:HashSecret"),
            "Đã có mã TmnCode và HashSecret.", "Thiếu Vnpay:TmnCode hoặc Vnpay:HashSecret."));
        items.Add(Configured("google", "Đăng nhập Google", Has("Authentication:Google:ClientId") && Has("Authentication:Google:ClientSecret"),
            "Đã có ClientId và ClientSecret.", "Thiếu Authentication:Google:ClientId/ClientSecret."));
        items.Add(Configured("facebook", "Đăng nhập Facebook", Has("Authentication:Facebook:AppId") && Has("Authentication:Facebook:AppSecret"),
            "Đã có AppId và AppSecret.", "Thiếu Authentication:Facebook:AppId/AppSecret."));
        items.Add(new("weather", "API thời tiết", "NotIntegrated", "Dự án chưa tích hợp dịch vụ thời tiết."));

        return new AdminSystemStatus(DateTimeOffset.UtcNow, environment.EnvironmentName, databaseName, server, items);
    }

    private AdminIntegrationStatus Email()
    {
        const string name = "Gửi mail (mã OTP, vé)";
        string? pickup = configuration["Email:PickupDirectory"];
        if (!string.IsNullOrWhiteSpace(pickup) && Path.IsPathFullyQualified(pickup))
            return new("email", name, "Ok", $"Chế độ thử: ghi email ra thư mục {pickup}.");
        string? address = configuration["Email:GmailAddress"];
        string password = (configuration["Email:GmailAppPassword"] ?? "").Replace(" ", "");
        if (MailAddress.TryCreate(address, out var mail) && password.Length == 16)
            return new("email", name, "Ok", $"Gửi qua Gmail {Mask(mail.Address)}.");
        return new("email", name, "NotConfigured", "Thiếu Email:GmailAddress / Email:GmailAppPassword (16 ký tự).");
    }

    private bool Has(string key) => !string.IsNullOrWhiteSpace(configuration[key]);

    private static AdminIntegrationStatus Configured(string key, string name, bool ok, string okDetail, string missingDetail) =>
        new(key, name, ok ? "Ok" : "NotConfigured", ok ? okDetail : missingDetail);

    private static string Mask(string email)
    {
        int at = email.IndexOf('@');
        return at <= 2 ? email : email[..2] + new string('*', at - 2) + email[at..];
    }
}
