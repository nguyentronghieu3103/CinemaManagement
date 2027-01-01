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
internal sealed partial class ShiftOptionsDialog : Form
{
    private readonly InternalPosApiClient api;

    internal ShiftOptionsDialog(InternalPosApiClient api, PosShiftOptions options)
    {
        InitializeComponent();
        this.api = api;
        templates.DefaultValuesNeeded += (_, e) => e.Row.Cells[colTemplatesActive.Index].Value = true;
        terminals.DefaultValuesNeeded += (_, e) => e.Row.Cells[colTerminalsActive.Index].Value = true;
        // Dòng trống cuối lưới được tạo trước khi Designer đặt chiều cao dòng.
        foreach (var grid in new[] { templates, terminals })
            grid.Rows[grid.NewRowIndex].Height = grid.RowTemplate.Height;

        foreach (var t in options.Templates)
            templates.Rows[templates.Rows.Add(t.Label, t.StartLocal.ToString("HH:mm"), t.EndLocal.ToString("HH:mm"), t.IsActive)].Tag = t.Id;
        foreach (var t in options.Terminals)
            terminals.Rows[terminals.Rows.Add(t.Code, t.Name, t.IsActive)].Tag = t.Id;

        addTemplate.Click += (_, _) => AddRow(templates, ["Ca mới", "08:00", "14:00", true]);
        deleteTemplate.Click += (_, _) => DeleteSelectedRow(templates, "ca làm");
        addTerminal.Click += (_, _) => AddTerminal();
        deleteTerminal.Click += (_, _) => DeleteSelectedRow(terminals, "quầy bán");
        save.Click += async (_, _) => await SaveAsync(save);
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
        var used = terminals.Rows.Cast<DataGridViewRow>().Select(row => CellText(row, colTerminalsCode))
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
            string label = CellText(row, colTemplatesLabel);
            if (label.Length == 0)
            {
                // Dòng mới còn trống hoàn toàn thì bỏ qua, vì chưa có gì để mất.
                if (row.Tag is null && CellText(row, colTemplatesStart).Length == 0 && CellText(row, colTemplatesEnd).Length == 0)
                    continue;
                ShowRowError(row, colTemplatesLabel, "Tên ca không được để trống. Muốn bỏ ca này, hãy bấm \"Xóa ca\".");
                return;
            }
            if (!seenShifts.Add(label))
            {
                MessageBox.Show(this, $"Tên ca \"{label}\" bị trùng. Vui lòng đặt tên khác nhau.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!TryTime(CellText(row, colTemplatesStart), out var start) || !TryTime(CellText(row, colTemplatesEnd), out var end))
            {
                MessageBox.Show(this, $"Ca \"{label}\": nhập giờ theo dạng HH:mm, ví dụ 08:00.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (start == end)
            {
                MessageBox.Show(this, $"Ca \"{label}\": giờ bắt đầu và kết thúc không được trùng nhau.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            shiftRows.Add(new PosShiftTemplate(row.Tag as int? ?? 0, label, start, end, row.Cells[colTemplatesActive.Index].Value is true));
        }

        var terminalRows = new List<PosTerminal>();
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (DataGridViewRow row in terminals.Rows)
        {
            if (row.IsNewRow)
                continue;
            string code = CellText(row, colTerminalsCode).ToUpperInvariant();
            string name = CellText(row, colTerminalsName);
            if (row.Tag is null && code.Length == 0 && name.Length == 0)
                continue;
            if (code.Length == 0 || name.Length == 0)
            {
                ShowRowError(row, code.Length == 0 ? colTerminalsCode : colTerminalsName,
                    "Mỗi quầy bán cần nhập đầy đủ cả Mã quầy và Tên quầy. Muốn bỏ quầy này, hãy bấm \"Xóa quầy\".");
                return;
            }
            if (!PosShiftRules.IsValidTerminalCode(code))
            {
                ShowRowError(row, colTerminalsCode, $"Mã quầy \"{code}\" không hợp lệ. {PosShiftRules.TerminalCodeError}");
                return;
            }
            if (!seenCodes.Add(code))
            {
                MessageBox.Show(this, $"Mã quầy \"{code}\" bị trùng.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            terminalRows.Add(new PosTerminal(row.Tag as int? ?? 0, code, name, row.Cells[colTerminalsActive.Index].Value is true));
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
    private void ShowRowError(DataGridViewRow row, DataGridViewColumn column, string message)
    {
        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (row.DataGridView is not { } grid)
            return;
        grid.Focus();
        grid.CurrentCell = row.Cells[column.Index];
    }

    private static string CellText(DataGridViewRow row, DataGridViewColumn column) => row.Cells[column.Index].Value?.ToString()?.Trim() ?? "";

    private static bool TryTime(string value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
}
