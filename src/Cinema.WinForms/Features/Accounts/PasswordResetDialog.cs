using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Accounts;

/// <summary>
/// Đặt lại mật khẩu cho tài khoản khác. Quản lý nhập lại mật khẩu đăng nhập của chính mình để xác thực,
/// rồi nhập mật khẩu mới theo đúng quy tắc (danh sách điều kiện sáng dần khi gõ).
/// </summary>
internal sealed partial class PasswordResetDialog : Form
{
    internal PasswordResetDialog(string loginName)
    {
        InitializeComponent();
        lblAccount.Text = $"Đặt lại mật khẩu cho tài khoản \"{loginName}\".";
        FormUi.WireReveal(current, showCurrent);
        FormUi.WireReveal(newPassword, showNewPassword);
        FormUi.WireReveal(confirm, showConfirm);

        current.TextChanged += (_, _) => { FormUi.SetError(errCurrent, null); UpdateRules(); };
        newPassword.TextChanged += (_, _) => { FormUi.SetError(errNew, null); FormUi.SetError(errConfirm, null); UpdateRules(); };
        confirm.TextChanged += (_, _) => { FormUi.SetError(errConfirm, null); UpdateRules(); };
        ok.Click += (_, _) => Submit();
        UpdateRules();
    }

    internal string CurrentPassword => current.Text;
    internal string NewPassword => newPassword.Text;
    internal bool MustChangePassword => mustChange.Checked;

    private void Submit()
    {
        bool valid = true;
        if (string.IsNullOrEmpty(current.Text))
        {
            FormUi.SetError(errCurrent, "Vui lòng nhập mật khẩu hiện tại của bạn để xác thực.");
            valid = false;
        }
        else
            FormUi.SetError(errCurrent, null);

        string value = newPassword.Text;
        if (string.IsNullOrEmpty(value))
        {
            FormUi.SetError(errNew, "Vui lòng nhập mật khẩu mới.");
            valid = false;
        }
        else if (!InternalPasswordRules.IsValid(value))
        {
            FormUi.SetError(errNew, InternalPasswordRules.ErrorMessage);
            valid = false;
        }
        else
            FormUi.SetError(errNew, null);

        if (string.IsNullOrEmpty(confirm.Text) || confirm.Text != value)
        {
            FormUi.SetError(errConfirm, "Mật khẩu nhập lại không khớp với mật khẩu mới.");
            valid = false;
        }
        else
            FormUi.SetError(errConfirm, null);

        if (!valid)
            return;

        DialogResult = DialogResult.OK;
    }

    private void UpdateRules()
    {
        string value = newPassword.Text;
        bool length = value.Length is >= 12 and <= 128, upper = value.Any(char.IsUpper),
            lower = value.Any(char.IsLower), digit = value.Any(char.IsDigit),
            match = value.Length > 0 && value == confirm.Text;
        Mark(ruleLength, length);
        Mark(ruleUpper, upper);
        Mark(ruleLower, lower);
        Mark(ruleDigit, digit);
        Mark(ruleMatch, match);
    }

    private static void Mark(Label rule, bool met)
    {
        rule.Text = (met ? "✔ " : "• ") + rule.Tag;
        rule.ForeColor = met ? UiTheme.Success : UiTheme.TextMuted;
    }
}
