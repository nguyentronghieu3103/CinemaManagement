using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Ma trận quyền theo vai trò (Quản lý, Nhân viên). Bỏ tick "Xem" thì các quyền còn lại của chức năng đó bị bỏ và khóa;
/// ô xám là thao tác chức năng đó không có. Nhân viên được bán vé hoặc yêu cầu hoàn vé thì luôn có đủ quyền "Mở & bàn giao ca".
/// </summary>
internal sealed class RolePermissionsView : AdminView
{
    private static readonly (string Code, string Label)[] Actions =
    [
        (PermissionCatalog.View, "Xem"), (PermissionCatalog.Create, "Thêm"), (PermissionCatalog.Edit, "Sửa"),
        (PermissionCatalog.Delete, "Xóa"), (PermissionCatalog.Export, "Xuất"),
        (PermissionCatalog.Approve, "Duyệt")
    ];

    private readonly InternalAdminApiClient api;
    private readonly ComboBox role = ManagerUi.FilterBox(180, "Quản lý", "Nhân viên");
    private readonly DataGridView grid = new();
    private readonly Button save = AdminUi.SaveButton("LƯU PHÂN QUYỀN (F2)");
    private string loadedRole = "Manager";
    private bool updating;

    internal RolePermissionsView(InternalAdminApiClient api) : base("Phân quyền")
    {
        this.api = api;
        SaveShortcut = save;

        var card = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        toolbar.Controls.Add(new Label { Text = "Vai trò:", AutoSize = true, Margin = new Padding(0, 10, 8, 0) });
        role.Margin = new Padding(0, 6, 8, 0);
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
        {
            var column = new DataGridViewCheckBoxColumn { Name = code, HeaderText = label, FillWeight = 70 };
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Add(column);
        }
        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        grid.CellValueChanged += (_, e) =>
        {
            if (updating || e.RowIndex < 0)
                return;
            if (grid.Columns[e.ColumnIndex].Name == PermissionCatalog.View)
                ApplyViewRule(grid.Rows[e.RowIndex]);
            ApplyShiftRule(grant: true);
        };

        var hint = AdminUi.Note("Admin luôn có toàn quyền. Các ô hiển thị dấu gạch ngang (—) là thao tác không tồn tại ở chức năng đó; bỏ tick \"Xem\" sẽ tự khóa các quyền còn lại của dòng. " +
            "Nhân viên được bán vé hoặc yêu cầu hoàn vé thì tự có quyền \"Mở & bàn giao ca\".");
        hint.UseMnemonic = false;
        hint.Height = 48;
        hint.Margin = new Padding(0, 0, 0, 8);

        card.Controls.Add(grid);
        card.Controls.Add(AdminUi.Gap(DockStyle.Top, 8));
        card.Controls.Add(hint);
        card.Controls.Add(toolbar);
        card.Controls.Add(AdminUi.Gap(DockStyle.Bottom, 12));
        card.Controls.Add(save);
        Body.Controls.Add(card);

        role.SelectedIndexChanged += async (_, _) => await ReloadAsync();
        save.Click += async (_, _) => await SaveAsync();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private string SelectedRole => role.SelectedIndex == 1 ? "Employee" : "Manager";

    private async Task ReloadAsync()
    {
        string roleCode = SelectedRole;
        AdminPermissions? permissions = null;
        if (!await RunAsync(async () => permissions = await api.GetPermissionsAsync(roleCode, CancellationToken.None)) || permissions is null)
            return;

        loadedRole = roleCode;
        var granted = permissions.Items.Select(p => (p.Feature, p.Action)).ToHashSet();
        updating = true;
        grid.Rows.Clear();
        foreach (var feature in PermissionCatalog.ForRole(roleCode))
        {
            var row = grid.Rows[grid.Rows.Add()];
            row.Tag = feature;
            row.Cells["feature"].Value = feature.Label;
            foreach (var (action, _) in Actions)
            {
                bool applicable = feature.Actions.Contains(action);
                if (!applicable)
                {
                    var naCell = new DataGridViewTextBoxCell { Value = "—" };
                    row.Cells[action] = naCell;
                    naCell.ReadOnly = true;
                    naCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    naCell.Style.BackColor = naCell.Style.SelectionBackColor = UiTheme.MainBg;
                    naCell.Style.ForeColor = naCell.Style.SelectionForeColor = UiTheme.TextMuted;
                    naCell.ToolTipText = "Chức năng này không có thao tác này.";
                }
                else
                {
                    row.Cells[action].Value = granted.Contains((feature.Code, action));
                }
            }
            ApplyViewRule(row);
        }
        ApplyShiftRule(grant: false);
        updating = false;
        grid.ClearSelection();
    }

    /// <summary>Không có quyền Xem thì không thể Thêm/Sửa/Xóa/Xuất.</summary>
    private void ApplyViewRule(DataGridViewRow row)
    {
        if (row.Tag is not PermissionCatalog.Feature feature)
            return;
        bool canView = row.Cells[PermissionCatalog.View].Value is true;
        bool wasUpdating = updating;
        updating = true;
        foreach (var (action, _) in Actions.Skip(1))
        {
            if (!feature.Actions.Contains(action))
                continue;
            var cell = row.Cells[action];
            if (!canView)
                cell.Value = false;
            cell.ReadOnly = !canView;
            cell.Style.BackColor = canView ? UiTheme.CardBg : UiTheme.MainBg;
        }
        updating = wasUpdating;
    }

    /// <summary>
    /// Bán vé và chi hoàn tiền cần ca đang mở: khi Nhân viên có một trong hai quyền này thì các ô quyền ca được tick và khóa lại.
    /// Lúc mới tải (grant = false) chỉ khóa ô đã tick, để hiện đúng những gì đang lưu.
    /// </summary>
    private void ApplyShiftRule(bool grant)
    {
        if (loadedRole != "Employee" || Row("shifts") is not { Tag: PermissionCatalog.Feature feature } shifts)
            return;
        string[] requiredBy = PermissionCatalog.NeedsShift.Select(Row).OfType<DataGridViewRow>()
            .Where(row => row.Cells[PermissionCatalog.Create].Value is true)
            .Select(row => $"\"{row.Cells["feature"].Value}\"").ToArray();
        bool required = requiredBy.Length > 0;
        bool wasUpdating = updating;
        updating = true;
        if (required && grant)
            foreach (string action in feature.Actions)
                shifts.Cells[action].Value = true;
        ApplyViewRule(shifts);
        var view = shifts.Cells[PermissionCatalog.View];
        view.ReadOnly = false;
        view.Style.BackColor = UiTheme.CardBg;
        if (required)
            foreach (string action in feature.Actions)
                if (shifts.Cells[action] is { Value: true } cell)
                {
                    cell.ReadOnly = true;
                    cell.Style.BackColor = UiTheme.MainBg;
                }
        foreach (string action in feature.Actions)
            shifts.Cells[action].ToolTipText = required ? $"Cần có vì Nhân viên đang có quyền {string.Join(" và ", requiredBy)}." : "";
        updating = wasUpdating;
    }

    private DataGridViewRow? Row(string code) => grid.Rows.Cast<DataGridViewRow>()
        .FirstOrDefault(row => row.Tag is PermissionCatalog.Feature feature && feature.Code == code);

    private async Task SaveAsync()
    {
        grid.EndEdit();
        ApplyShiftRule(grant: true);
        var items = new List<AdminPermission>();
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.Tag is not PermissionCatalog.Feature feature)
                continue;
            foreach (var (action, _) in Actions)
                if (feature.Actions.Contains(action) && row.Cells[action].Value is true)
                    items.Add(new AdminPermission(feature.Code, action));
        }

        string label = AdminUi.RoleLabel(loadedRole);
        if (!AdminUi.Confirm(FindForm(), $"Lưu {items.Count} quyền cho vai trò {label}? Thay đổi có hiệu lực ngay."))
            return;
        if (await RunAsync(() => api.ReplacePermissionsAsync(loadedRole, new AdminPermissionsInput(items), CancellationToken.None)))
            AdminUi.Info(FindForm(), $"Đã lưu phân quyền cho {label}.");
    }
}
