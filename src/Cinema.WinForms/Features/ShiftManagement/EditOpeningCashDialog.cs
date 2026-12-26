using Cinema.Shared;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShiftManagement;

/// <summary>Nhập lại quỹ đầu ca khi lúc mở ca gõ nhầm.</summary>
internal sealed class EditOpeningCashDialog : Form
{
    private readonly NumericUpDown amount = new()
    {
        Maximum = 9_999_999_999_999_999_999m, ThousandsSeparator = true, Dock = DockStyle.Fill,
        AccessibleName = "Quỹ đầu ca đúng"
    };

    internal EditOpeningCashDialog(decimal current)
    {
        Text = "Sửa quỹ đầu ca";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(420, 150);
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        amount.Value = current;

        var layout = new TableLayoutPanel { ColumnCount = 2, RowCount = 3, Padding = new Padding(12), Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(Caption("Đang ghi"), 0, 0);
        layout.Controls.Add(Caption(AuditoriumSeat.FormatPrice(current)), 1, 0);
        layout.Controls.Add(Caption("Quỹ đúng (đ)"), 0, 1);
        layout.Controls.Add(amount, 1, 1);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "Lưu", AutoSize = true };
        save.Click += (_, _) =>
        {
            if (!PosShiftRules.IsValidOpeningCash(amount.Value))
            {
                MessageBox.Show(this, PosShiftRules.OpeningCashError, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                amount.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        };
        var cancel = new Button { Text = "Quay lại", AutoSize = true, DialogResult = DialogResult.Cancel };
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        layout.Controls.Add(actions, 0, 2);
        layout.SetColumnSpan(actions, 2);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = cancel;
        Shown += (_, _) =>
        {
            amount.Focus();
            amount.Select(0, amount.Text.Length);
        };
    }

    internal decimal Amount => amount.Value;

    private static Label Caption(string text) => new()
    {
        Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
    };
}
