using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

/// <summary>Nhập lý do trước khi trả vé bấm nhầm về "chưa vào".</summary>
internal sealed class UndoCheckInDialog : Form
{
    private readonly TextBox reason = new()
    {
        Multiline = true, MaxLength = PosCheckInUndo.MaxReasonLength, Dock = DockStyle.Fill, AccessibleName = "Lý do hoàn tác"
    };

    internal UndoCheckInDialog(string seats)
    {
        Text = "Hoàn tác vé qua cổng";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(440, 210);
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;

        var layout = new TableLayoutPanel { ColumnCount = 1, RowCount = 4, Padding = new Padding(12), Dock = DockStyle.Fill };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(Caption($"Ghế {seats} sẽ trở lại \"chưa vào\" và khách quét lại được. Admin xem được thao tác này trong nhật ký."), 0, 0);
        layout.Controls.Add(Caption("Lý do (bắt buộc)"), 0, 1);
        layout.Controls.Add(reason, 0, 2);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "Hoàn tác", AutoSize = true, DialogResult = DialogResult.OK, Enabled = false };
        var cancel = new Button { Text = "Quay lại", AutoSize = true, DialogResult = DialogResult.Cancel };
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        layout.Controls.Add(actions, 0, 3);
        Controls.Add(layout);
        reason.TextChanged += (_, _) => save.Enabled = Reason.Length > 0;
        AcceptButton = save;
        CancelButton = cancel;
        Shown += (_, _) => reason.Focus();
    }

    internal string Reason => reason.Text.Trim();

    private static Label Caption(string text) => new()
    {
        Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
    };
}
