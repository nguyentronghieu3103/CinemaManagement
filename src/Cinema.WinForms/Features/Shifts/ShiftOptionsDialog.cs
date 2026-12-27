using System.Globalization;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Shifts;

/// <summary>
/// Quản lý tạo danh sách ca làm mẫu (tên, giờ bắt đầu, giờ kết thúc) và quầy bán (mã, tên).
/// Nhân viên chọn trong hai danh sách này khi mở ca. Có nút Thêm / Xóa rõ ràng và cho phép sửa trực tiếp trên lưới.
/// </summary>
internal sealed class ShiftOptionsDialog : Form
{
    private readonly InternalPosApiClient api;
    private readonly DataGridView templates = Grid();
    private readonly DataGridView terminals = Grid();

    internal ShiftOptionsDialog(InternalPosApiClient api, PosShiftOptions options)
    {
        this.api = api;
        Text = "Ca làm & quầy bán";
        Font = UiTheme.Body;
        BackColor = UiTheme.MainBg;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        ClientSize = new Size(780, 560);
        Padding = new Padding(16);

        templates.Columns.Add(new DataGridViewTextBoxColumn { Name = "label", HeaderText = "Tên ca", FillWeight = 140, MaxInputLength = 50 });
        templates.Columns.Add(new DataGridViewTextBoxColumn { Name = "start", HeaderText = "Bắt đầu (HH:mm)", FillWeight = 80, MaxInputLength = 5 });
        templates.Columns.Add(new DataGridViewTextBoxColumn { Name = "end", HeaderText = "Kết thúc (HH:mm)", FillWeight = 80, MaxInputLength = 5 });
        templates.Columns.Add(new DataGridViewCheckBoxColumn { Name = "active", HeaderText = "Đang dùng", FillWeight = 55 });
        terminals.Columns.Add(new DataGridViewTextBoxColumn { Name = "code", HeaderText = "Mã quầy", FillWeight = 80, MaxInputLength = 24 });
        terminals.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", HeaderText = "Tên quầy", FillWeight = 160, MaxInputLength = 80 });
        terminals.Columns.Add(new DataGridViewCheckBoxColumn { Name = "active", HeaderText = "Đang dùng", FillWeight = 55 });
        templates.DefaultValuesNeeded += (_, e) => e.Row.Cells["active"].Value = true;
        terminals.DefaultValuesNeeded += (_, e) => e.Row.Cells["active"].Value = true;

        foreach (var t in options.Templates)
            templates.Rows[templates.Rows.Add(t.Label, t.StartLocal.ToString("HH:mm"), t.EndLocal.ToString("HH:mm"), t.IsActive)].Tag = t.Id;
        foreach (var t in options.Terminals)
            terminals.Rows[terminals.Rows.Add(t.Code, t.Name, t.IsActive)].Tag = t.Id;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        layout.Controls.Add(SectionHeader("Ca làm mẫu", "+ Thêm ca", "Xóa ca",
            () => AddRow(templates, ["Ca mới", "08:00", "14:00", true]),
            () => DeleteSelectedRow(templates, "ca làm")), 0, 0);
        layout.Controls.Add(templates, 0, 1);
        layout.Controls.Add(SectionHeader("Quầy bán", "+ Thêm quầy", "Xóa quầy",
            AddTerminal,
            () => DeleteSelectedRow(terminals, "quầy bán")), 0, 2);
        layout.Controls.Add(terminals, 0, 3);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 8, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var hint = new Label
        {
            Text = "Nhấp vào ô để sửa trực tiếp · Dùng nút Thêm / Xóa rồi bấm Lưu.",
            ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
        };
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        var save = UiTheme.PrimaryButton("Lưu");
        save.Width = 110;
        var cancel = UiTheme.SecondaryButton("Đóng");
        cancel.Width = 90;
        cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.AddRange([save, cancel]);
        footer.Controls.Add(hint, 0, 0);
        footer.Controls.Add(buttons, 1, 0);
        layout.Controls.Add(footer, 0, 4);
        Controls.Add(layout);
        CancelButton = cancel;

        save.Click += async (_, _) => await SaveAsync(save);
    }

    private static Control SectionHeader(string title, string addText, string deleteText, Action onAdd, Action onDelete)
    {
        var bar = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 2) };
        var lbl = new Label
        {
            Text = title.ToUpperInvariant(), Font = UiTheme.H3, ForeColor = UiTheme.TextMain,
            Dock = DockStyle.Left, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 4, 0, 0)
        };
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = Padding.Empty
        };
        var btnAdd = UiTheme.SecondaryButton(addText);
        btnAdd.Size = new Size(106, 28);
        btnAdd.Click += (_, _) => onAdd();
        var btnDel = UiTheme.DangerOutlineButton(deleteText);
        btnDel.Size = new Size(92, 28);
        btnDel.Click += (_, _) => onDelete();
        actions.Controls.AddRange([btnAdd, btnDel]);
        bar.Controls.Add(lbl);
        bar.Controls.Add(actions);
        return bar;
    }

    private static void AddRow(DataGridView grid, object[] values)
    {
        grid.EndEdit();
        int idx = grid.Rows.Add(values);
        grid.ClearSelection();
        grid.CurrentCell = grid.Rows[idx].Cells[0];
        grid.BeginEdit(true);
    }

    /// <summary>Gợi ý số quầy nhỏ nhất chưa dùng.</summary>
    private void AddTerminal()
    {
        terminals.EndEdit();
        var used = terminals.Rows.Cast<DataGridViewRow>().Select(row => CellText(row, "code"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        int number = 1;
        while (used.Contains($"QUAY-{number:D2}"))
            number++;
        AddRow(terminals, [$"QUAY-{number:D2}", $"Quầy vé {number}", true]);
    }

    private void DeleteSelectedRow(DataGridView grid, string itemLabel)
    {
        grid.EndEdit();
        var row = grid.CurrentRow;
        if (row is null || row.IsNewRow)
        {
            MessageBox.Show(this, $"Hãy chọn một dòng {itemLabel} cần xóa.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        grid.Rows.Remove(row);
    }

    private async Task SaveAsync(Button save)
    {
        templates.EndEdit();
        terminals.EndEdit();
        var shiftRows = new List<PosShiftTemplate>();
        var seenShifts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (DataGridViewRow row in templates.Rows)
        {
            if (row.IsNewRow)
                continue;
            string label = CellText(row, "label");
            if (label.Length == 0)
            {
                // Dòng mới còn trống hoàn toàn thì bỏ qua, vì chưa có gì để mất.
                if (row.Tag is null && CellText(row, "start").Length == 0 && CellText(row, "end").Length == 0)
                    continue;
                ShowRowError(row, "label", "Tên ca không được để trống. Muốn bỏ ca này, hãy bấm \"Xóa ca\".");
                return;
            }
            if (!seenShifts.Add(label))
            {
                MessageBox.Show(this, $"Tên ca \"{label}\" bị trùng. Vui lòng đặt tên khác nhau.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!TryTime(CellText(row, "start"), out var start) || !TryTime(CellText(row, "end"), out var end))
            {
                MessageBox.Show(this, $"Ca \"{label}\": nhập giờ theo dạng HH:mm, ví dụ 08:00.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (start == end)
            {
                MessageBox.Show(this, $"Ca \"{label}\": giờ bắt đầu và kết thúc không được trùng nhau.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            shiftRows.Add(new PosShiftTemplate(row.Tag as int? ?? 0, label, start, end, row.Cells["active"].Value is true));
        }

        var terminalRows = new List<PosTerminal>();
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (DataGridViewRow row in terminals.Rows)
        {
            if (row.IsNewRow)
                continue;
            string code = CellText(row, "code").ToUpperInvariant();
            string name = CellText(row, "name");
            if (row.Tag is null && code.Length == 0 && name.Length == 0)
                continue;
            if (code.Length == 0 || name.Length == 0)
            {
                ShowRowError(row, code.Length == 0 ? "code" : "name",
                    "Mỗi quầy bán cần nhập đầy đủ cả Mã quầy và Tên quầy. Muốn bỏ quầy này, hãy bấm \"Xóa quầy\".");
                return;
            }
            if (!PosShiftRules.IsValidTerminalCode(code))
            {
                ShowRowError(row, "code", $"Mã quầy \"{code}\" không hợp lệ. {PosShiftRules.TerminalCodeError}");
                return;
            }
            if (!seenCodes.Add(code))
            {
                MessageBox.Show(this, $"Mã quầy \"{code}\" bị trùng.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            terminalRows.Add(new PosTerminal(row.Tag as int? ?? 0, code, name, row.Cells["active"].Value is true));
        }

        save.Enabled = false;
        bool saved = await ManagerUi.RunAsync(this, () => api.SaveShiftOptionsAsync(new PosShiftOptions(shiftRows, terminalRows), CancellationToken.None));
        save.Enabled = true;
        if (!saved)
            return;
        MessageBox.Show(this, "Đã lưu ca làm và quầy bán. Nhân viên sẽ chọn trong danh sách này khi mở ca.", Text,
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.OK;
    }

    /// <summary>Báo lỗi và đưa con trỏ tới ô cần sửa.</summary>
    private void ShowRowError(DataGridViewRow row, string column, string message)
    {
        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (row.DataGridView is not { } grid)
            return;
        grid.Focus();
        grid.CurrentCell = row.Cells[column];
    }

    private static string CellText(DataGridViewRow row, string column) => row.Cells[column].Value?.ToString()?.Trim() ?? "";

    private static bool TryTime(string value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    private static DataGridView Grid()
    {
        var grid = UiTheme.Grid();
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = false;
        grid.AllowUserToAddRows = true;
        grid.AllowUserToDeleteRows = true;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        grid.EditMode = DataGridViewEditMode.EditOnEnter;
        return grid;
    }
}
