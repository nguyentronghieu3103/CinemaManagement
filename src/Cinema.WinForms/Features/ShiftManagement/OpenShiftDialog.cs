using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.ShiftManagement;

internal sealed class OpenShiftDialog : Form
{
    private readonly TextBox terminal = new() { MaxLength = 24, Dock = DockStyle.Fill };
    private readonly TextBox shiftLabel = new() { MaxLength = 50, Dock = DockStyle.Fill, Text = "Ca bán" };
    private readonly NumericUpDown openingCash = new()
    {
        Maximum = 9_999_999_999_999_999_999m, ThousandsSeparator = true, Dock = DockStyle.Fill
    };
    private readonly TextBox note = new() { MaxLength = 400, Dock = DockStyle.Fill, Multiline = true };

    internal OpenShiftDialog(string? lastTerminal)
    {
        Text = "Mở ca bán";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(460, 255);
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        terminal.Text = lastTerminal ?? "";

        var layout = new TableLayoutPanel { ColumnCount = 2, RowCount = 5, Padding = new Padding(12), Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        AddField(layout, 0, "Mã quầy", terminal);
        AddField(layout, 1, "Tên ca", shiftLabel);
        AddField(layout, 2, "Quỹ đầu ca (đ)", openingCash);
        AddField(layout, 3, "Ghi chú", note);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var accept = new Button { Text = "Mở ca", AutoSize = true };
        var cancel = new Button { Text = "Quay lại", AutoSize = true, DialogResult = DialogResult.Cancel };
        accept.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(terminal.Text) || string.IsNullOrWhiteSpace(shiftLabel.Text))
            {
                MessageBox.Show(this, "Nhập mã quầy và tên ca.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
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

    internal PosOpenShift Input => new(terminal.Text, shiftLabel.Text, openingCash.Value, note.Text);

    private static void AddField(TableLayoutPanel layout, int row, string caption, Control input)
    {
        layout.Controls.Add(new Label { Text = caption, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        layout.Controls.Add(input, 1, row);
    }
}
