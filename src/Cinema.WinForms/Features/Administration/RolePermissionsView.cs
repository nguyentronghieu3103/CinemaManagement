using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Ma trận quyền theo vai trò: chức năng × thao tác (Xem/Thêm/Sửa/Xóa/Xuất).
/// Mã chức năng khớp với đoạn đường dẫn API Quản lý (api/internal/manager/{feature}) mà ManagerPermissionMiddleware kiểm tra.
/// </summary>
internal sealed class RolePermissionsView : AdminView
{
    private static readonly (string Code, string Label)[] Features =
    [
        ("reports", "Báo cáo & Dashboard"),
        ("movies", "Phim"),
        ("auditoriums", "Phòng chiếu & sơ đồ ghế"),
        ("showtimes", "Lịch chiếu & giá vé"),
        ("inventory", "Bắp nước & kho"),
        ("members", "Thành viên & khách")
    ];

    private static readonly (string Code, string Label)[] Actions =
        [("View", "Xem"), ("Create", "Thêm"), ("Edit", "Sửa"), ("Delete", "Xóa"), ("Export", "Xuất")];

    private readonly InternalAdminApiClient api;
    private readonly ComboBox role = ManagerUi.FilterBox(180, "Quản lý", "Nhân viên");
    private readonly DataGridView grid = new();
    private readonly Label note = AdminUi.Note("");
    private readonly Button save = AdminUi.SaveButton("LƯU PHÂN QUYỀN (F2)");
    private string loadedRole = "Manager";

    internal RolePermissionsView(InternalAdminApiClient api) : base("Phân quyền")
    {
        this.api = api;
        SaveShortcut = save;

        var card = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        toolbar.Controls.Add(new Label { Text = "Vai trò:", AutoSize = true, Margin = new Padding(0, 10, 8, 0) });
        role.Margin = new System.Windows.Forms.Padding(0, 6, 8, 0);
        toolbar.Controls.Add(role);

        UiTheme.StyleGrid(grid);
        grid.Dock = DockStyle.Fill;
        grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = grid.AllowUserToResizeRows = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        grid.ColumnHeadersHeight = 38;
        grid.RowTemplate.Height = 36;
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "feature", HeaderText = "Chức năng", ReadOnly = true, FillWeight = 220 });
        foreach (var (code, label) in Actions)
            grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = code, HeaderText = label, FillWeight = 70 });
        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };

        var spacer = AdminUi.Gap(DockStyle.Bottom, 12);
        card.Controls.Add(grid);
        card.Controls.Add(note);
        card.Controls.Add(toolbar);
        card.Controls.Add(spacer);
        card.Controls.Add(save);
        Body.Controls.Add(card);

        role.SelectedIndexChanged += async (_, _) => await ReloadAsync();
        save.Click += async (_, _) => await SaveAsync();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private string SelectedRole => AdminUi.RoleCode(role.Text) ?? "Manager";

    private async Task ReloadAsync()
    {
        string roleCode = SelectedRole;
        note.Text = roleCode == "Manager"
            ? "Admin luôn có toàn quyền. Quyền của Quản lý được kiểm tra ở mọi API Quản lý – bỏ tick là API trả 403 ngay."
            : "Ma trận của Nhân viên được lưu lại, nhưng back-end hiện mới áp dụng ma trận quyền cho API Quản lý.";

        AdminPermissions? permissions = null;
        if (!await RunAsync(async () => permissions = await api.GetPermissionsAsync(roleCode, CancellationToken.None)) || permissions is null)
            return;

        loadedRole = roleCode;
        var granted = permissions.Items.Select(p => (p.Feature, p.Action)).ToHashSet();
        var features = Features.ToList();
        foreach (var extra in permissions.Items.Select(p => p.Feature).Distinct().Where(f => features.All(x => x.Code != f)))
            features.Add((extra, extra));

        grid.Rows.Clear();
        foreach (var (code, label) in features)
        {
            int index = grid.Rows.Add();
            var row = grid.Rows[index];
            row.Tag = code;
            row.Cells["feature"].Value = label;
            foreach (var (action, _) in Actions)
                row.Cells[action].Value = granted.Contains((code, action));
            // Xuất chỉ có ý nghĩa với báo cáo.
            if (code != "reports")
                row.Cells["Export"].ReadOnly = true;
        }
    }

    private async Task SaveAsync()
    {
        grid.EndEdit();
        var items = new List<AdminPermission>();
        foreach (DataGridViewRow row in grid.Rows)
        foreach (var (action, _) in Actions)
            if (row.Cells[action].Value is true)
                items.Add(new AdminPermission((string)row.Tag!, action));

        string label = AdminUi.RoleLabel(loadedRole);
        if (!AdminUi.Confirm(FindForm(), $"Lưu {items.Count} quyền cho vai trò {label}? Thay đổi có hiệu lực ngay."))
            return;
        if (await RunAsync(() => api.ReplacePermissionsAsync(loadedRole, new AdminPermissionsInput(items), CancellationToken.None)))
            AdminUi.Info(FindForm(), $"Đã lưu phân quyền cho {label}.");
    }
}
