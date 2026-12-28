using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

/// <summary>Nhập lý do trước khi trả vé bấm nhầm về "chưa vào".</summary>
internal sealed partial class UndoCheckInDialog : Form
{
    internal UndoCheckInDialog(string seats)
    {
        InitializeComponent();
        reason.MaxLength = PosCheckInUndo.MaxReasonLength;
        note.Text = $"Ghế {seats} sẽ trở lại \"chưa vào\" và khách quét lại được. Admin xem được thao tác này trong nhật ký.";
        save.Enabled = false;
        reason.TextChanged += (_, _) => save.Enabled = Reason.Length > 0;
        Shown += (_, _) => reason.Focus();
    }

    internal string Reason => reason.Text.Trim();
}
