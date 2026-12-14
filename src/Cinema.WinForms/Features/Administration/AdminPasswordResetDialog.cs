using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Hộp thoại đặt lại mật khẩu cho tài khoản khác. Admin phải nhập lại mật khẩu của chính mình
/// (back-end kiểm tra lại) trước khi thao tác nhạy cảm này được thực hiện.
/// </summary>
internal sealed class AdminPasswordResetDialog : Form
{
    private readonly TextBox current = Password("Mật khẩu của bạn (Admin)");
    private readonly TextBox newPassword = Password("≥ 12 ký tự, có chữ hoa, chữ thường và số");
    private readonly TextBox confirm = Password("Nhập lại mật khẩu mới");
    private readonly CheckBox mustChange = new() { Text = "Bắt buộc đổi mật khẩu ở lần đăng nhập tới", Checked = true, AutoSize = true };

    internal AdminPasswordResetDialog(string loginName)
    {
        Text = "Đặt lại mật khẩu";
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 330);
        Padding = new Padding(22, 18, 22, 18);

        var fields = AdminUi.FieldStack();
        fields.Controls.Add(new Label { Text = $"Đặt lại mật khẩu cho tài khoản \"{loginName}\".", AutoSize = true, Font = UiTheme.H3, Margin = new Padding(0, 0, 0, 6) });
        AdminUi.AddField(fields, "Xác thực lại – mật khẩu hiện tại của bạn", current);
        AdminUi.AddField(fields, "Mật khẩu mới", newPassword);
        AdminUi.AddField(fields, "Xác nhận mật khẩu mới", confirm);
        mustChange.Margin = new Padding(0, 10, 0, 0);
        fields.Controls.Add(mustChange);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft };
        var ok = AdminUi.Sized(UiTheme.DangerOutlineButton("Đặt lại"), 100);
        var cancel = AdminUi.Sized(UiTheme.SecondaryButton("Hủy"), 90);
        cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.AddRange([ok, cancel]);

        Controls.Add(fields);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;

        ok.Click += (_, _) =>
        {
            if (string.IsNullOrEmpty(current.Text) || string.IsNullOrEmpty(newPassword.Text))
            {
                AdminUi.Info(this, "Cần nhập mật khẩu của bạn và mật khẩu mới.");
                return;
            }
            if (newPassword.Text != confirm.Text)
            {
                AdminUi.Info(this, "Mật khẩu xác nhận không khớp.");
                return;
            }
            DialogResult = DialogResult.OK;
        };
    }

    internal string CurrentPassword => current.Text;
    internal string NewPassword => newPassword.Text;
    internal bool MustChangePassword => mustChange.Checked;

    private static TextBox Password(string placeholder) => new() { UseSystemPasswordChar = true, PlaceholderText = placeholder };
}
