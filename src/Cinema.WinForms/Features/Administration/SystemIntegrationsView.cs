using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Hệ thống &amp; API ngoài: kiểm tra kết nối CSDL và trạng thái cấu hình các dịch vụ (Gemini, gửi mail, VNPay, Google, Facebook).
/// Khóa bí mật không được gửi qua mạng tới máy khách nên chỉnh trong appsettings / user-secrets của Cinema.Web.
/// </summary>
internal sealed class SystemIntegrationsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly DataGridView grid = AdminUi.Grid(("name", "Dịch vụ", 110), ("state", "Trạng thái", 60), ("detail", "Chi tiết", 220));
    private readonly Label summary = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Body };

    internal SystemIntegrationsView(InternalAdminApiClient api) : base("Hệ thống & API ngoài")
    {
        this.api = api;

        var card = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        var check = AdminUi.Sized(UiTheme.PrimaryButton("Kiểm tra tất cả"), 140);
        summary.Margin = new Padding(8, 10, 0, 0);
        toolbar.Controls.AddRange([check, summary]);
        card.Controls.Add(grid);
        card.Controls.Add(toolbar);
        card.Controls.Add(AdminUi.Note(
            "Vì lý do bảo mật, khóa API và chuỗi kết nối không hiển thị/sửa từ máy khách. Cấu hình trong " +
            "appsettings.json hoặc User Secrets của Cinema.Web (chuột phải project → Manage User Secrets) rồi khởi động lại server."));
        Body.Controls.Add(card);

        check.Click += async (_, _) => await ReloadAsync();
        SaveShortcut = check;
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        AdminSystemStatus? status = null;
        if (!await RunAsync(async () => status = await api.GetSystemStatusAsync(CancellationToken.None)) || status is null)
            return;
        summary.Text = $"Môi trường: {status.Environment} · Máy chủ CSDL: {status.DatabaseServer ?? "—"} · " +
                       $"Kiểm tra lúc {AdminUi.LocalTime(status.CheckedAt)}";
        grid.Rows.Clear();
        foreach (var item in status.Items)
        {
            int index = grid.Rows.Add(item.Name, StateLabel(item.State), item.Detail);
            grid.Rows[index].Cells["state"].Style.ForeColor = item.State switch
            {
                "Ok" => UiTheme.Success,
                "Error" => UiTheme.Danger,
                "NotConfigured" => UiTheme.Amber,
                _ => UiTheme.TextMuted
            };
        }
        grid.ClearSelection();
    }

    private static string StateLabel(string state) => state switch
    {
        "Ok" => "● Tốt",
        "Error" => "● Lỗi",
        "NotConfigured" => "● Chưa cấu hình",
        "NotIntegrated" => "○ Chưa tích hợp",
        _ => state
    };
}
