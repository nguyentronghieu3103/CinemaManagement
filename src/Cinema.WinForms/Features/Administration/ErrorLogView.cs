using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Nhật ký lỗi của server (mọi log Warning trở lên, kể cả ngoại lệ toàn cục). Bỏ tick ngày = các lỗi gần nhất
/// kể từ lần khởi động server; chọn ngày = đọc file nhật ký của ngày đó.
/// </summary>
internal sealed partial class ErrorLogView : AdminView
{
    private readonly InternalAdminApiClient api;

    internal ErrorLogView(InternalAdminApiClient api)
    {
        InitializeComponent();
        this.api = api;
        AdminUi.DrawBorders(listCard, detailCard);
        AdminUi.SelectFirst(level);

        filter.Click += async (_, _) => await ReloadAsync();
        keyword.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await ReloadAsync();
        };
        grid.SelectionChanged += (_, _) => ShowSelected();
        SaveShortcut = filter;
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        string? levelFilter = level.SelectedIndex > 0 ? level.Text : null;
        AdminErrorLogPage? page = null;
        if (!await RunAsync(async () => page = await api.GetErrorLogsAsync(AdminUi.DateValue(date), levelFilter,
                keyword.Text.Trim(), 300, CancellationToken.None)) || page is null)
            return;

        countLabel.Text = page.Total > page.Items.Count
            ? $"Hiện {page.Items.Count}/{page.Total} dòng mới nhất"
            : $"{page.Total} dòng";
        grid.Rows.Clear();
        foreach (var row in page.Items)
        {
            int index = grid.Rows.Add(row.OccurredAt.ToLocalTime().ToString("dd/MM HH:mm:ss"), row.Level,
                ShortCategory(row.Category), FirstLine(row.Message));
            grid.Rows[index].Tag = row;
            grid.Rows[index].Cells[colLevel.Index].Style.ForeColor = row.Level == "Warning" ? UiTheme.Amber : UiTheme.Danger;
        }
        if (grid.Rows.Count == 0)
            details.Text = AdminUi.DateValue(date) is null
                ? "Chưa có lỗi nào kể từ lần khởi động server. Chọn ngày để xem nhật ký đã lưu."
                : "Không có lỗi nào trong ngày đã chọn.";
        else
            ShowSelected();
    }

    private void ShowSelected()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminErrorLogRow row)
            return;
        details.Text =
            $"Thời gian: {row.OccurredAt.ToLocalTime():dd/MM/yyyy HH:mm:ss}\r\n" +
            $"Mức độ:    {row.Level}\r\n" +
            $"Nguồn:     {row.Category}\r\n" +
            $"Đường dẫn: {row.RequestPath ?? "—"}\r\n\r\n" +
            row.Message.Replace("\n", "\r\n") +
            (row.Exception is null ? "" : "\r\n\r\n" + row.Exception.Replace("\r\n", "\n").Replace("\n", "\r\n"));
    }

    private static string ShortCategory(string category)
    {
        int dot = category.LastIndexOf('.');
        return dot >= 0 && dot < category.Length - 1 ? category[(dot + 1)..] : category;
    }

    private static string FirstLine(string message)
    {
        int newline = message.IndexOfAny(['\r', '\n']);
        return newline > 0 ? message[..newline] : message;
    }
}
