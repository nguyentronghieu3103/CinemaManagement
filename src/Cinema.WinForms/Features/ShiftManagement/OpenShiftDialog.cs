using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.ShiftManagement;

/// <summary>
/// Mở ca bán. Nếu Quản lý đã tạo danh sách quầy và ca làm mẫu thì nhân viên chọn trong danh sách;
/// chưa có danh sách thì nhập tay như trước.
/// </summary>
internal sealed partial class OpenShiftDialog : Form
{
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
        InitializeComponent();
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
        // Có danh sách thì hiện ô chọn, chưa có thì hiện ô nhập tay (hai ô nằm chồng nhau trong cùng một khung).
        terminalPick.Visible = pickTerminal;
        terminalText.Visible = !pickTerminal;
        shiftPick.Visible = pickShift;
        shiftText.Visible = !pickShift;

        bool noActiveOption = pickTerminal && terminals.Count == 0 || pickShift && templates.Count == 0;
        accept.Enabled = !noActiveOption;
        if (noActiveOption)
        {
            note.PlaceholderText = "Chưa có quầy hoặc ca đang hoạt động. Liên hệ Quản lý.";
            note.ReadOnly = true;
        }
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
}
