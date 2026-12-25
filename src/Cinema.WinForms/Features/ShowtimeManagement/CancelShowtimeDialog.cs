using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Administration;

namespace Cinema.WinForms.Features.ShowtimeManagement;

/// <summary>Nhập lý do hủy suất. Lý do được gửi cho khách qua email nên bắt buộc phải có.</summary>
internal sealed class CancelShowtimeDialog : Form
{
    // Bằng giới hạn của server và cột RefundRequests.Reason.
    private const int MaxReasonLength = 400;

    private readonly TextBox reason = new()
    {
        Multiline = true, MaxLength = MaxReasonLength, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
        AccessibleName = "Lý do hủy suất"
    };
    private readonly Label error = AdminUi.ErrorLabel();

    internal CancelShowtimeDialog(string showtime)
    {
        Text = "Hủy suất chiếu";
        Font = UiTheme.Body;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(480, 270);
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;

        var layout = new TableLayoutPanel { ColumnCount = 1, RowCount = 5, Padding = new Padding(12), Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.Controls.Add(Caption(showtime), 0, 0);
        layout.Controls.Add(Caption($"Lý do hủy, khách sẽ đọc được trong email (tối đa {MaxReasonLength} ký tự) *"), 0, 1);
        layout.Controls.Add(reason, 0, 2);
        layout.Controls.Add(error, 0, 3);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "Hủy suất", AutoSize = true };
        var back = new Button { Text = "Quay lại", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) =>
        {
            if (Reason.Length == 0)
            {
                AdminUi.SetError(error, "Nhập lý do hủy suất.");
                reason.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        };
        reason.TextChanged += (_, _) => AdminUi.SetError(error, null);
        actions.Controls.Add(save);
        actions.Controls.Add(back);
        layout.Controls.Add(actions, 0, 4);
        Controls.Add(layout);
        AcceptButton = save;
        CancelButton = back;
        Shown += (_, _) => reason.Focus();
    }

    internal string Reason => reason.Text.Trim();

    private static Label Caption(string text) => new()
    {
        Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
    };
}
