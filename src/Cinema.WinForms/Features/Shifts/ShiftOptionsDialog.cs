using System.Globalization;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Shifts;

/// <summary>
/// Quản lý tạo danh sách ca làm mẫu (tên, giờ bắt đầu, giờ kết thúc) và quầy bán (mã, tên).
/// Nhân viên chọn trong hai danh sách này khi mở ca. Thêm dòng ở cuối bảng, chọn dòng rồi bấm Delete để xóa.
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
        ClientSize = new Size(760, 520);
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
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.Controls.Add(Title("Ca làm mẫu"), 0, 0);
        layout.Controls.Add(templates, 0, 1);
        layout.Controls.Add(Title("Quầy bán"), 0, 2);
        layout.Controls.Add(terminals, 0, 3);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var save = UiTheme.PrimaryButton("Lưu");
        save.Width = 110;
        var cancel = UiTheme.SecondaryButton("Đóng");
        cancel.Width = 90;
        cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.AddRange([save, cancel]);
        layout.Controls.Add(buttons, 0, 4);
        Controls.Add(layout);
        CancelButton = cancel;

        save.Click += async (_, _) => await SaveAsync(save);
    }

    private async Task SaveAsync(Button save)
    {
        templates.EndEdit();
        terminals.EndEdit();
        var shiftRows = new List<PosShiftTemplate>();
        foreach (DataGridViewRow row in templates.Rows)
        {
            if (row.IsNewRow)
                continue;
            string label = CellText(row, "label");
            if (label.Length == 0)
                continue;
            if (!TryTime(CellText(row, "start"), out var start) || !TryTime(CellText(row, "end"), out var end))
            {
                MessageBox.Show(this, $"Ca \"{label}\": nhập giờ theo dạng HH:mm, ví dụ 08:00.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            shiftRows.Add(new PosShiftTemplate(row.Tag as int? ?? 0, label, start, end, row.Cells["active"].Value is true));
        }

        var terminalRows = new List<PosTerminal>();
        foreach (DataGridViewRow row in terminals.Rows)
        {
            if (row.IsNewRow || CellText(row, "code").Length == 0)
                continue;
            terminalRows.Add(new PosTerminal(row.Tag as int? ?? 0, CellText(row, "code").ToUpperInvariant(), CellText(row, "name"),
                row.Cells["active"].Value is true));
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

    private static string CellText(DataGridViewRow row, string column) => row.Cells[column].Value?.ToString()?.Trim() ?? "";

    private static bool TryTime(string value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    private static Label Title(string text) => new()
    {
        Text = text.ToUpperInvariant(), Font = UiTheme.H3, ForeColor = UiTheme.TextMain, Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.BottomLeft
    };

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
