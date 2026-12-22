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
        backup.Enabled = false;
        try
        {
            if (!await RunAsync(async () => created = await api.BackupAsync(CancellationToken.None)) || created is null)
                return;
        }
        finally
        {
            backup.Enabled = true;
        }
        AdminUi.Info(FindForm(), $"Đã sao lưu: {created.FilePath}");
        await ReloadAsync();
    }

    private async Task RestoreAsync()
    {
        if (Selected is not { SchemaCompatible: true } row)
            return;
        if (!AdminUi.Confirm(FindForm(),
                $"Phục hồi CSDL về bản {row.FileName} ({AdminUi.LocalTime(row.FinishedAt)})?\n\n" +
                "Mọi dữ liệu phát sinh sau thời điểm này sẽ mất, mọi người đang dùng hệ thống bị ngắt kết nối. " +
                "Nên sao lưu bản hiện tại trước khi phục hồi."))
            return;
        if (AdminUi.AskPassword(FindForm(), "Phục hồi cơ sở dữ liệu.") is not { } password)
            return;
        if (!await RunAsync(() => api.RestoreAsync(row.Id, password, CancellationToken.None)))
            return;
        AdminUi.Info(FindForm(),
            "Đã phục hồi CSDL. Nếu bản sao lưu không có tài khoản/mật khẩu hiện tại, hãy đăng xuất và đăng nhập lại.");
        await ReloadAsync();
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
