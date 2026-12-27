using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.ShiftManagement;

/// <summary>
/// Mở ca bán. Nếu Quản lý đã tạo danh sách quầy và ca làm mẫu thì nhân viên chọn trong danh sách;
/// chưa có danh sách thì nhập tay như trước.
/// </summary>
internal sealed class OpenShiftDialog : Form
{
    private readonly TextBox terminalText = new() { MaxLength = 24, Dock = DockStyle.Fill };
    private readonly TextBox shiftText = new() { MaxLength = 50, Dock = DockStyle.Fill, Text = "Ca bán" };
    private readonly ComboBox terminalPick = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox shiftPick = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly NumericUpDown openingCash = new()
    {
        Maximum = 9_999_999_999_999_999_999m, ThousandsSeparator = true, Dock = DockStyle.Fill
    };
    private readonly TextBox note = new() { MaxLength = 400, Dock = DockStyle.Fill, Multiline = true };
    private readonly bool pickTerminal;
    private readonly bool pickShift;

    private sealed record TerminalItem(PosTerminal Terminal)
    {
        public override string ToString() => $"{Terminal.Code} – {Terminal.Name}";
    }

    private sealed record ShiftItem(PosShiftTemplate Template)
    {
        public override string ToString() => $"{Template.Label} ({Template.StartLocal:HH\\:mm}–{Template.EndLocal:HH\\:mm})";
    }

    internal OpenShiftDialog(string? lastTerminal, PosShiftOptions? options = null)
    {
        Text = "Mở ca bán";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(480, 265);
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        terminalText.Text = lastTerminal ?? "";

        var terminals = options?.Terminals.Where(t => t.IsActive).ToList() ?? [];
        var templates = options?.Templates.Where(t => t.IsActive).ToList() ?? [];
        pickTerminal = options?.TerminalsConfigured == true || terminals.Count > 0;
        pickShift = options?.TemplatesConfigured == true || templates.Count > 0;
        foreach (var terminal in terminals)
            terminalPick.Items.Add(new TerminalItem(terminal));
        foreach (var template in templates)
            shiftPick.Items.Add(new ShiftItem(template));
        if (terminals.Count > 0)
            terminalPick.SelectedItem = terminalPick.Items.Cast<TerminalItem>()
                .FirstOrDefault(item => item.Terminal.Code == lastTerminal) ?? terminalPick.Items[0];
        if (templates.Count > 0)
            shiftPick.SelectedItem = shiftPick.Items.Cast<ShiftItem>().FirstOrDefault(item => IsNow(item.Template)) ?? shiftPick.Items[0];

        var layout = new TableLayoutPanel { ColumnCount = 2, RowCount = 5, Padding = new Padding(12), Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        AddField(layout, 0, "Quầy", pickTerminal ? terminalPick : terminalText);
        AddField(layout, 1, "Ca làm", pickShift ? shiftPick : shiftText);
        AddField(layout, 2, "Quỹ đầu ca (đ)", openingCash);
        AddField(layout, 3, "Ghi chú", note);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        bool noActiveOption = pickTerminal && terminals.Count == 0 || pickShift && templates.Count == 0;
        var accept = new Button { Text = "Mở ca", AutoSize = true, Enabled = !noActiveOption };
        if (noActiveOption)
        {
            note.PlaceholderText = "Chưa có quầy hoặc ca đang hoạt động. Liên hệ Quản lý.";
            note.ReadOnly = true;
        }
        var cancel = new Button { Text = "Quay lại", AutoSize = true, DialogResult = DialogResult.Cancel };
        accept.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(TerminalCode) || string.IsNullOrWhiteSpace(ShiftLabel))
            {
                MessageBox.Show(this, "Chọn quầy và ca làm.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!pickTerminal && !PosShiftRules.IsValidTerminalCode(TerminalCode))
            {
                MessageBox.Show(this, PosShiftRules.TerminalCodeError, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                terminalText.Focus();
                return;
            }
            if (!PosShiftRules.IsValidOpeningCash(openingCash.Value))
            {
                MessageBox.Show(this, PosShiftRules.OpeningCashError, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                openingCash.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
        };
        actions.Controls.Add(accept);
        actions.Controls.Add(cancel);
        layout.Controls.Add(actions, 0, 4);
        layout.SetColumnSpan(actions, 2);
        Controls.Add(layout);
        AcceptButton = accept;
        CancelButton = cancel;
    }

    private string TerminalCode => pickTerminal
        ? (terminalPick.SelectedItem as TerminalItem)?.Terminal.Code ?? ""
        : terminalText.Text.Trim().ToUpperInvariant();

    private string ShiftLabel => pickShift
        ? (shiftPick.SelectedItem as ShiftItem)?.Template.Label ?? ""
        : shiftText.Text;

    internal PosOpenShift Input => new(TerminalCode, ShiftLabel, openingCash.Value, note.Text);

    /// <summary>Ca có khung giờ chứa giờ hiện tại (kể cả ca qua 0h) được chọn sẵn.</summary>
    private static bool IsNow(PosShiftTemplate template)
    {
        var now = TimeOnly.FromDateTime(DateTime.Now);
        return template.StartLocal < template.EndLocal
            ? now >= template.StartLocal && now < template.EndLocal
            : now >= template.StartLocal || now < template.EndLocal;
    }

    private static void AddField(TableLayoutPanel layout, int row, string caption, Control input)
    {
        layout.Controls.Add(new Label { Text = caption, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        layout.Controls.Add(input, 1, row);
    }
}
