using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Nhật ký hoạt động (audit log): ai đã làm gì, trên đối tượng nào, lúc nào.</summary>
internal sealed class AuditLogView : AdminView
{
    private const int PageSize = 50;

    private static readonly (string Code, string Label)[] KnownActions =
    [
        ("AccountCreated", "Tạo tài khoản"),
        ("AccountUpdated", "Sửa tài khoản"),
        ("AccountEnabled", "Mở khóa tài khoản"),
        ("AccountDisabled", "Khóa tài khoản"),
        ("AccountDeleted", "Xóa tài khoản"),
        ("PasswordReset", "Đặt lại mật khẩu"),
        ("PermissionsUpdated", "Cập nhật phân quyền"),
        ("SettingsUpdated", "Sửa cấu hình rạp"),
        ("MovieCreated", "Thêm phim"),
        ("MovieUpdated", "Sửa thông tin phim"),
        ("MovieLicenseUpdated", "Cập nhật cấp phép phim"),
        ("MovieDeleted", "Xóa phim"),
        ("DistributorCreated", "Thêm nhà phát hành"),
        ("DistributorUpdated", "Sửa nhà phát hành"),
        ("DistributorDeleted", "Xóa nhà phát hành"),
        ("AuditoriumCreated", "Thêm phòng chiếu"),
        ("AuditoriumUpdated", "Sửa phòng chiếu"),
        ("AuditoriumDeleted", "Xóa phòng chiếu"),
        ("ShiftClosedOnBehalf", "Quản lý đóng ca hộ"),
        ("SoldSeatsLocked", "Khóa ghế đã bán"),
        ("MemberUpdated", "Sửa hồ sơ thành viên"),
        ("MemberReactivated", "Mở lại hồ sơ thành viên"),
        ("DataCleanup", "Dọn dữ liệu rác"),
        ("DatabaseBackedUp", "Sao lưu CSDL"),
        ("DatabaseRestored", "Phục hồi CSDL"),
        ("BackupFileDeleted", "Xóa file sao lưu")
    ];

    private readonly InternalAdminApiClient api;
    private readonly ComboBox action = ManagerUi.FilterBox(200, ["Mọi hành động", .. KnownActions.Select(a => a.Label)]);
    private readonly DataGridView grid = AdminUi.Grid(("time", "Giờ", 80), ("actor", "Người dùng", 70),
        ("action", "Hành động", 90), ("entity", "Đối tượng", 120));
    private readonly Label pageLabel = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Margin = new Padding(8, 10, 8, 0) };
    private readonly Button prev = AdminUi.Sized(UiTheme.SecondaryButton("‹"), 40);
    private readonly Button next = AdminUi.Sized(UiTheme.SecondaryButton("›"), 40);
    private readonly Label actorValue = Value();
    private readonly Label actionValue = Value();
    private readonly Label entityValue = Value();
    private readonly Label timeValue = Value();
    private readonly TextBox details = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Top, Height = 160,
        Font = new Font("Consolas", 9F), BackColor = UiTheme.MainBg, BorderStyle = BorderStyle.None
    };
    private readonly Label refreshStatus = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Margin = new Padding(8, 10, 0, 0) };
    private int page = 1;
    private int totalPages = 1;

    internal AuditLogView(InternalAdminApiClient api) : base("Nhật ký hoạt động (Audit log)")
    {
        this.api = api;

        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        action.Margin = new Padding(0, 4, 8, 0);
        var filter = AdminUi.Sized(UiTheme.PrimaryButton("Lọc"), 70);
        var refresh = AdminUi.Sized(UiTheme.SecondaryButton("Làm mới"), 95);
        toolbar.Controls.AddRange([action, filter, refresh, refreshStatus]);
        var pager = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
        pager.Controls.AddRange([next, pageLabel, prev]);
        list.Controls.Add(grid);
        list.Controls.Add(pager);
        list.Controls.Add(toolbar);

        var detail = AdminUi.Card("Chi tiết thao tác", DockStyle.Right, 340);
        var fields = AdminUi.FieldStack();
        AdminUi.AddField(fields, "Người thực hiện", actorValue);
        AdminUi.AddField(fields, "Hành động", actionValue);
        AdminUi.AddField(fields, "Đối tượng", entityValue);
        AdminUi.AddField(fields, "Thời gian", timeValue);
        AdminUi.AddField(fields, "Dữ liệu chi tiết", details);
        detail.Controls.Add(fields);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(detail);

        filter.Click += async (_, _) => { page = 1; await ReloadAsync(); };
        refresh.Click += async (_, _) => await ReloadAsync();
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadAsync(); } };
        grid.SelectionChanged += (_, _) => ShowSelected();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        string? code = action.SelectedIndex > 0 ? KnownActions[action.SelectedIndex - 1].Code : null;
        AdminAuditPage? result = null;
        if (!await RunAsync(async () => result = await api.GetAuditAsync(code, page, PageSize, CancellationToken.None)) || result is null)
            return;

        totalPages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)PageSize));
        pageLabel.Text = $"Trang {page}/{totalPages} · {result.Total} thao tác";
        refreshStatus.Text = $"Đã cập nhật lúc {DateTime.Now:HH:mm:ss}";
        prev.Enabled = page > 1;
        next.Enabled = page < totalPages;

        grid.Rows.Clear();
        foreach (var row in result.Items)
        {
            int index = grid.Rows.Add(AdminUi.LocalTime(row.OccurredAt), row.Actor ?? "(hệ thống)", ActionLabel(row.Action),
                $"{row.EntityType} · {row.EntityKey}");
            grid.Rows[index].Tag = row;
        }
        if (grid.Rows.Count == 0)
        {
            foreach (var label in new[] { actorValue, actionValue, entityValue, timeValue })
                label.Text = "—";
            details.Text = "";
            return;
        }
        grid.ClearSelection();
        grid.Rows[0].Selected = true;
        grid.CurrentCell = grid.Rows[0].Cells[0];
        ShowSelected();
    }

    private void ShowSelected()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminAuditRow row)
            return;
        actorValue.Text = row.Actor ?? "(hệ thống)";
        actionValue.Text = ActionLabel(row.Action);
        entityValue.Text = $"{row.EntityType} · {row.EntityKey}";
        timeValue.Text = row.OccurredAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");
        details.Text = string.IsNullOrWhiteSpace(row.Details) ? "(không có)" : row.Details;
    }

    private static string ActionLabel(string code) =>
        KnownActions.FirstOrDefault(a => a.Code == code).Label ?? code;

    private static Label Value() => new() { AutoSize = true, Font = UiTheme.H3, ForeColor = UiTheme.TextMain, Text = "—" };
}
