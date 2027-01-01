using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Accounts;

/// <summary>
/// Bảng quyền của Nhân viên; Quản lý luôn có toàn quyền. Bỏ tick "Xem" thì các quyền còn lại của chức năng đó bị bỏ và khóa;
/// ô xám là thao tác chức năng đó không có. Được bán vé hoặc yêu cầu hoàn vé thì luôn có đủ quyền "Mở & bàn giao ca".
/// </summary>
internal sealed partial class EmployeePermissionsView : ManagerView
{
    private static readonly (string Code, string Label)[] Actions =
    [
        (PermissionCatalog.View, "Xem"), (PermissionCatalog.Create, "Thêm"), (PermissionCatalog.Edit, "Sửa")
    ];

    private readonly InternalManagerApiClient api;
    private bool updating;

    internal EmployeePermissionsView(InternalManagerApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = save;
        FormUi.DrawBorders(card);

        // Khi chạy, mỗi cột mang mã thao tác để các hàm bên dưới tìm ô bằng row.Cells[action].
        colFeature.Name = "feature";
        colView.Name = PermissionCatalog.View;
        colCreate.Name = PermissionCatalog.Create;
        colEdit.Name = PermissionCatalog.Edit;
        foreach (var (action, _) in Actions)
            grid.Columns[action]!.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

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

        save.Click += async (_, _) => await SaveAsync();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        EmployeePermissions? permissions = null;
        if (!await RunAsync(async () => permissions = await api.GetEmployeePermissionsAsync(CancellationToken.None)) || permissions is null)
            return;

        var granted = permissions.Items.Select(p => (p.Feature, p.Action)).ToHashSet();
        updating = true;
        grid.Rows.Clear();
        foreach (var feature in PermissionCatalog.Employee)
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

    /// <summary>Không có quyền Xem thì không thể Thêm/Sửa.</summary>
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
        if (Row("shifts") is not { Tag: PermissionCatalog.Feature feature } shifts)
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
        var items = new List<FeaturePermission>();
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.Tag is not PermissionCatalog.Feature feature)
                continue;
            foreach (var (action, _) in Actions)
                if (feature.Actions.Contains(action) && row.Cells[action].Value is true)
                    items.Add(new FeaturePermission(feature.Code, action));
        }

        if (!FormUi.Confirm(FindForm(), $"Lưu {items.Count} quyền cho vai trò Nhân viên? Thay đổi có hiệu lực ngay."))
            return;
        if (await RunAsync(() => api.ReplaceEmployeePermissionsAsync(new EmployeePermissionsInput(items), CancellationToken.None)))
            FormUi.Info(FindForm(), "Đã lưu phân quyền cho Nhân viên.");
    }
}
