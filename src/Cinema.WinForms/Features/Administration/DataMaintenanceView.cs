using System.Globalization;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Bảo trì dữ liệu: kiểm tra toàn vẹn (ghế giữ quá hạn, đơn treo, vé bất thường, suất của phim/phòng không hợp lệ…)
/// và dọn dữ liệu rác an toàn (trả ghế giữ quá hạn, hủy đơn nháp quá 24 giờ). Dọn dẹp cần nhập lại mật khẩu.
/// </summary>
internal sealed partial class DataMaintenanceView : AdminView
{
    private readonly InternalAdminApiClient api;

    internal DataMaintenanceView(InternalAdminApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = cleanup;
        AdminUi.DrawBorders(listCard, cleanupCard);

        check.Click += async (_, _) => await CheckAsync();
        grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].Tag is AdminIntegrityCheck { Count: > 0, Severity: not "Ok" } item)
                await ShowDetailsAsync(item);
        };
        cleanup.Click += async (_, _) => await CleanupAsync();
    }

    protected override Task LoadDataAsync() => CheckAsync();

    private async Task CheckAsync()
    {
        AdminIntegrityReport? report = null;
        if (!await RunAsync(async () => report = await api.GetIntegrityAsync(CancellationToken.None)) || report is null)
            return;
        checkedAt.Text = "Lần kiểm tra cuối: " + AdminUi.LocalTime(report.CheckedAt);
        databaseSize.Text = report.DatabaseSizeMb.ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN")) + " MB";
        int canFix = report.Items.Where(item => item.CanFix).Sum(item => item.Count);
        fixable.Text = canFix == 0 ? "Không có gì cần dọn" : $"{canFix} bản ghi";
        cleanup.Enabled = canFix > 0;

        grid.Rows.Clear();
        foreach (var item in report.Items)
        {
            int index = grid.Rows.Add(item.Name, item.Count, item.Severity switch
            {
                "Ok" => "✔ Ổn",
                "Warning" => "⚠ Cảnh báo",
                _ => "✖ Lỗi"
            }, item.Description);
            grid.Rows[index].Tag = item;
            grid.Rows[index].Cells[colResult.Index].Style.ForeColor = item.Severity switch
            {
                "Ok" => UiTheme.Success,
                "Warning" => UiTheme.Amber,
                _ => UiTheme.Danger
            };
        }
        grid.ClearSelection();
    }

    private async Task ShowDetailsAsync(AdminIntegrityCheck item)
    {
        AdminIntegrityDetails? details = null;
        if (!await RunAsync(async () => details = await api.GetIntegrityDetailsAsync(item.Key, CancellationToken.None)) || details is null)
            return;
        using (var modal = new IntegrityDetailModal(api, item, details))
            if (modal.ShowDialog(FindForm()) != DialogResult.OK)
                return;
        await CheckAsync();
    }

    private async Task CleanupAsync()
    {
        if (AdminUi.AskPassword(FindForm(), "Dọn dẹp dữ liệu rác (không hoàn tác được).") is not { } password)
            return;
        AdminCleanupResult? result = null;
        if (!await RunAsync(async () => result = await api.CleanupAsync(password, CancellationToken.None)) || result is null)
            return;
        AdminUi.Info(FindForm(), $"Đã trả {result.ReleasedSeatHolds} ghế giữ quá hạn và hủy {result.CancelledStaleOrders} đơn treo.");
        await CheckAsync();
    }
}
