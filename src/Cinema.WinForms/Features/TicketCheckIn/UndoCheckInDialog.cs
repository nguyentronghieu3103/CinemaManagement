using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.TicketCheckIn;

/// <summary>Nhập lý do trước khi trả vé bấm nhầm về "chưa vào".</summary>
internal sealed partial class UndoCheckInDialog : Form
{
    internal UndoCheckInDialog(string seats, Func<string, CancellationToken, Task<string?>>? aiDraftReason = null)
    {
        InitializeComponent();
        reason.MaxLength = PosCheckInUndo.MaxReasonLength;
        note.Text = $"Ghế {seats} sẽ trở lại \"chưa vào\" và khách quét lại được. Quản lý xem được thao tác này trong nhật ký.";
        save.Enabled = false;
        reason.TextChanged += (_, _) => save.Enabled = Reason.Length > 0;
        Shown += (_, _) => reason.Focus();

        if (aiDraftReason is not null)
        {
            var btnAi = UiTheme.SecondaryButton("✨ AI Soạn lý do");
            btnAi.ForeColor = UiTheme.Primary;
            btnAi.FlatAppearance.BorderColor = UiTheme.Primary;
            btnAi.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnAi.Height = 28;
            btnAi.Width = 132;
            btnAi.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnAi.Location = new Point(reason.Left, save.Top + Math.Max(0, (save.Height - 28) / 2));
            btnAi.Click += async (_, _) =>
            {
                string raw = Reason;
                if (string.IsNullOrWhiteSpace(raw))
                {
                    MessageBox.Show(this, "Nhập vài từ ngắn (VD: bấm nhầm ghế) rồi bấm AI Soạn lý do.", "AI Soạn lý do");
                    reason.Focus();
                    return;
                }
                btnAi.Enabled = false;
                btnAi.Text = "✨ Đang soạn…";
                try
                {
                    string? drafted = await aiDraftReason(raw, CancellationToken.None);
                    if (!IsDisposed && !string.IsNullOrWhiteSpace(drafted))
                    {
                        reason.Text = drafted.Length > reason.MaxLength ? drafted[..reason.MaxLength] : drafted;
                        reason.SelectionStart = reason.TextLength;
                    }
                }
                finally
                {
                    if (!IsDisposed)
                    {
                        btnAi.Enabled = true;
                        btnAi.Text = "✨ AI Soạn lý do";
                    }
                }
            };
            Controls.Add(btnAi);
            btnAi.BringToFront();
        }
    }

    internal string Reason => reason.Text.Trim();
}
