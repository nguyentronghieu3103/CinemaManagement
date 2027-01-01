using System.Globalization;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Sao lưu toàn bộ CSDL ra file .bak (thư mục sao lưu của SQL Server) và phục hồi từ một bản trong lịch sử.
/// Phục hồi ngắt mọi kết nối và ghi đè dữ liệu hiện tại nên bắt buộc nhập lại mật khẩu.
/// </summary>
internal sealed partial class BackupRestoreView : AdminView
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private readonly InternalAdminApiClient api;

    internal BackupRestoreView(InternalAdminApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = backup;
        AdminUi.DrawBorders(listCard, backupCard);

        refresh.Click += async (_, _) => await ReloadAsync();
        grid.SelectionChanged += (_, _) => ShowSelected();
        backup.Click += async (_, _) => await BackupAsync();
        restore.Click += async (_, _) => await RestoreAsync();
        deleteFile.Click += async (_, _) => await DeleteFileAsync();
        restore.Enabled = deleteFile.Enabled = false;
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private AdminBackupRow? Selected => grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as AdminBackupRow : null;

    private async Task ReloadAsync()
    {
        AdminBackupOverview? overview = null;
        if (!await RunAsync(async () => overview = await api.GetBackupsAsync(CancellationToken.None)) || overview is null)
            return;
        database.Text = overview.DatabaseName;
        databaseSize.Text = overview.DatabaseSizeMb.ToString("#,##0.##", Vi) + " MB";
        directory.Text = overview.BackupDirectory ?? "Chưa xác định – khai báo Backup:Directory trong appsettings";
        grid.Rows.Clear();
        foreach (var row in overview.Items)
        {
            int index = grid.Rows.Add(row.FileName, AdminUi.LocalTime(row.FinishedAt),
                row.SizeMb.ToString("#,##0.##", Vi) + " MB", row.CreatedBy ?? "—", row.FileExists ? "Còn" : "Đã xóa");
            grid.Rows[index].Tag = row;
            grid.Rows[index].Cells[colExists.Index].Style.ForeColor = row.FileExists ? UiTheme.Success : UiTheme.TextMuted;
        }
        refreshStatus.Text = $"Đã cập nhật lúc {DateTime.Now:HH:mm:ss} ({overview.Items.Count} bản sao lưu)";
        if (grid.Rows.Count == 0)
        {
            selected.Text = "Chưa có bản sao lưu nào.";
            restore.Enabled = deleteFile.Enabled = false;
        }
        else
            ShowSelected();
    }

    private void ShowSelected()
    {
        if (Selected is not { } row)
            return;
        selected.Text = $"{row.FileName}\n{AdminUi.LocalTime(row.FinishedAt)}" +
            (row.SchemaCompatible ? "" : "\nChưa xác nhận tương thích với phiên bản này.");
        restore.Enabled = row.SchemaCompatible;
        deleteFile.Enabled = row.FileExists;
    }

    private async Task BackupAsync()
    {
        AdminBackupRow? created = null;
        if (!await WaitAsync("Đang sao lưu dữ liệu", async () => created = await api.BackupAsync(CancellationToken.None),
                "Chưa nhận được kết quả sao lưu. Máy chủ có thể vẫn đang làm. Chờ vài phút rồi bấm Làm mới để xem bản mới trong danh sách.") || created is null)
            return;
        AdminUi.Info(FindForm(), $"Đã sao lưu: {created.FilePath}");
        await ReloadAsync();
    }

    private async Task RestoreAsync()
    {
        if (Selected is not { SchemaCompatible: true } row)
            return;
        AdminRestoreCheck? check = null;
        if (!await RunAsync(async () => check = await api.GetRestoreCheckAsync(CancellationToken.None)) || check is null)
            return;
        if (!AdminUi.Confirm(FindForm(),
                $"Phục hồi CSDL về bản {row.FileName} ({AdminUi.LocalTime(row.FinishedAt)})?\n\n" +
                "Mọi dữ liệu phát sinh sau thời điểm này sẽ mất, mọi người đang dùng hệ thống bị ngắt kết nối. " +
                "App tự sao lưu dữ liệu hiện tại trước khi phục hồi." + UnfinishedWork(check)))
            return;
        if (AdminUi.AskPassword(FindForm(), "Phục hồi cơ sở dữ liệu.") is not { } password)
            return;

        AdminRestoreResult? result = null;
        string? backupProblem = null;
        async Task SendAsync(bool skipBackup)
        {
            backupProblem = null;
            try
            {
                result = await api.RestoreAsync(row.Id, new AdminRestoreInput(password, skipBackup), CancellationToken.None);
            }
            catch (PosPaymentApiException ex) when (ex.Code == "safety_backup_failed")
            {
                backupProblem = ex.Message;
            }
        }

        const string title = "Đang sao lưu dữ liệu hiện tại rồi phục hồi";
        const string noAnswer = "Chưa nhận được kết quả phục hồi. Máy chủ có thể vẫn đang làm, nên đừng phục hồi lại ngay.\n\n" +
            "Chờ vài phút rồi mở Nhật ký hoạt động: có dòng \"Phục hồi CSDL\" mới là đã xong.";
        if (!await WaitAsync(title, () => SendAsync(false), noAnswer))
            return;
        if (backupProblem is not null)
        {
            if (!AdminUi.Confirm(FindForm(), backupProblem + "\n\nVẫn phục hồi mà không sao lưu? Dữ liệu hiện tại sẽ mất hẳn.") ||
                !await WaitAsync("Đang phục hồi dữ liệu", () => SendAsync(true), noAnswer))
                return;
        }
        if (result is null)
            return;
        AdminUi.Info(FindForm(), "Đã phục hồi xong." +
            (result.SafetyBackup is { } file ? $"\n\nDữ liệu trước khi phục hồi được giữ ở:\n{file}" : "") +
            "\n\nNếu bản sao lưu không có tài khoản hoặc mật khẩu hiện tại, hãy đăng xuất và đăng nhập lại.");
        await ReloadAsync();
    }

    private static string UnfinishedWork(AdminRestoreCheck check)
    {
        if (!check.Checked)
            return "\n\nKhông đọc được dữ liệu hiện tại để kiểm tra ca đang mở và giao dịch đang chờ.";
        const int shown = 5;
        string text = "";
        if (check.OpenShifts.Count > 0)
            text += $"\n\nCÒN {check.OpenShifts.Count} CA ĐANG MỞ:" +
                string.Concat(check.OpenShifts.Take(shown).Select(shift => $"\n• {shift.Terminal} · {shift.Employee}")) +
                (check.OpenShifts.Count > shown ? $"\n• và {check.OpenShifts.Count - shown} ca khác" : "");
        if (check.PendingOrders > 0)
            text += $"\n\nCÒN {check.PendingOrders} GIAO DỊCH ĐANG CHỜ THANH TOÁN. Khách có thể đã trả tiền mà đơn bị mất.";
        return text.Length == 0 ? "" : text + "\n\nNên chờ xong các việc này rồi mới phục hồi.";
    }

    /// <summary>
    /// Chạy việc lâu trong một cửa sổ chờ, để Admin biết máy chủ còn đang làm và không bấm sang màn hình khác.
    /// </summary>
    private async Task<bool> WaitAsync(string title, Func<Task> operation, string noAnswer)
    {
        using var dialog = new OperationWaitDialog(title);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        void ShowElapsed() => dialog.ShowMessage($"{title}… {watch.Elapsed:mm\\:ss}\nDữ liệu lớn có thể mất vài phút. Đừng tắt app.");
        ShowElapsed();
        using var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (_, _) => ShowElapsed();
        timer.Start();

        Task<bool>? job = null;
        dialog.Shown += async (_, _) =>
        {
            job = ManagerUi.RunAsync(dialog, operation, noAnswer);
            await job;
            dialog.Close();
        };
        dialog.ShowDialog(FindForm());
        return job is not null && await job;
    }

    private async Task DeleteFileAsync()
    {
        if (Selected is not { } row)
            return;
        if (!AdminUi.Confirm(FindForm(), $"Xóa file {row.FileName} khỏi đĩa? Sau khi xóa không phục hồi từ bản này được nữa."))
            return;
        if (await RunAsync(() => api.DeleteBackupFileAsync(row.Id, CancellationToken.None)))
            await ReloadAsync();
    }

    private static Label Value() => new() { AutoSize = true, Font = UiTheme.H3, ForeColor = UiTheme.TextMain, Text = "—", MaximumSize = new System.Drawing.Size(310, 0) };
}
