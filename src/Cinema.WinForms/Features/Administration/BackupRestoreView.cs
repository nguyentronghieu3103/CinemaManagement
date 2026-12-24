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
internal sealed class BackupRestoreView : AdminView
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private readonly InternalAdminApiClient api;
    private readonly DataGridView grid = AdminUi.Grid(("file", "Tên file", 170), ("time", "Thời gian", 80),
        ("size", "Dung lượng", 55), ("by", "Người tạo", 80), ("exists", "File", 50));
    private readonly Label database = Value();
    private readonly Label databaseSize = Value();
    private readonly Label directory = Value();
    private readonly Label selected = Value();
    private readonly Label refreshStatus = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Margin = new Padding(8, 10, 0, 0) };
    private readonly Button backup = AdminUi.SaveButton("SAO LƯU .BAK NGAY (F2)");
    private readonly Button restore = UiTheme.DangerOutlineButton("Phục hồi từ bản đã chọn");
    private readonly Button deleteFile = UiTheme.DangerOutlineButton("Xóa file sao lưu");

    internal BackupRestoreView(InternalAdminApiClient api) : base("Sao lưu & phục hồi CSDL")
    {
        this.api = api;
        SaveShortcut = backup;

        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        var refresh = AdminUi.Sized(UiTheme.SecondaryButton("Làm mới"), 95);
        toolbar.Controls.AddRange([refresh, refreshStatus]);
        list.Controls.Add(grid);
        list.Controls.Add(toolbar);
        var right = AdminUi.Card("Sao lưu mới", DockStyle.Right, 360);
        var fields = AdminUi.FieldStack();
        AdminUi.AddField(fields, "Cơ sở dữ liệu", database);
        AdminUi.AddField(fields, "Kích thước hiện tại", databaseSize);
        AdminUi.AddField(fields, "Thư mục sao lưu (trên máy SQL Server)", directory);
        fields.Controls.Add(AdminUi.Section("Bản đang chọn"));
        AdminUi.AddField(fields, "File", selected);
        AdminUi.AddButton(fields, restore, 12);
        AdminUi.AddButton(fields, deleteFile);
        right.Controls.Add(fields);
        right.Controls.Add(backup);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(right);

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
            grid.Rows[index].Cells["exists"].Style.ForeColor = row.FileExists ? UiTheme.Success : UiTheme.TextMuted;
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
        using var dialog = new Form
        {
            Text = title, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(440, 130), ControlBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog, ShowInTaskbar = false, BackColor = UiTheme.CardBg, Font = UiTheme.Body,
            KeyPreview = true
        };
        var message = new Label { Bounds = new Rectangle(22, 18, 396, 58), ForeColor = UiTheme.TextMain, UseMnemonic = false };
        var bar = new ProgressBar { Bounds = new Rectangle(22, 86, 396, 18), Style = ProgressBarStyle.Marquee };
        dialog.Controls.AddRange([message, bar]);
        dialog.KeyDown += (_, e) => e.Handled = e is { Alt: true, KeyCode: Keys.F4 };

        var watch = System.Diagnostics.Stopwatch.StartNew();
        void ShowElapsed() => message.Text = $"{title}… {watch.Elapsed:mm\\:ss}\nDữ liệu lớn có thể mất vài phút. Đừng tắt app.";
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

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // BackupRestoreView
        // 
        Name = "BackupRestoreView";
        Size = new Size(1490, 605);
        ResumeLayout(false);

    }

    private static Label Value() => new() { AutoSize = true, Font = UiTheme.H3, ForeColor = UiTheme.TextMain, Text = "—", MaximumSize = new System.Drawing.Size(310, 0) };
}
