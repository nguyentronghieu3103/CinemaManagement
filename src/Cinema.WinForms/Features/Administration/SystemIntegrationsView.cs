using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Hệ thống &amp; API ngoài: kiểm tra kết nối CSDL và trạng thái cấu hình các dịch vụ (Gemini, gửi mail, VNPay, Google, Facebook).
/// Khóa bí mật không được gửi qua mạng tới máy khách nên chỉnh trong appsettings / user-secrets của Cinema.Web.
/// </summary>
internal sealed partial class SystemIntegrationsView : AdminView
{
    private readonly InternalAdminApiClient api;

    internal SystemIntegrationsView(InternalAdminApiClient api)
    {
        InitializeComponent();
        this.api = api;
        AdminUi.DrawBorders(card);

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
            grid.Rows[index].Cells[colState.Index].Style.ForeColor = item.State switch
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
