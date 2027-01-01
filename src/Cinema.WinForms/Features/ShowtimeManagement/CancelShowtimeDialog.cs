using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShowtimeManagement;

/// <summary>Nhập lý do hủy suất. Lý do được gửi cho khách qua email nên bắt buộc phải có.</summary>
internal sealed partial class CancelShowtimeDialog : Form
{
    // Bằng giới hạn của server và cột RefundRequests.Reason.
    private const int MaxReasonLength = 400;

    internal CancelShowtimeDialog(string showtime)
    {
        InitializeComponent();
        reason.MaxLength = MaxReasonLength;
        showtimeInfo.Text = showtime;
        lblReason.Text = $"Lý do hủy, khách sẽ đọc được trong email (tối đa {MaxReasonLength} ký tự) *";

        save.Click += (_, _) =>
        {
            if (Reason.Length == 0)
            {
                FormUi.SetError(error, "Nhập lý do hủy suất.");
                reason.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        };
        reason.TextChanged += (_, _) => FormUi.SetError(error, null);
        Shown += (_, _) => reason.Focus();
    }

    internal string Reason => reason.Text.Trim();
}
