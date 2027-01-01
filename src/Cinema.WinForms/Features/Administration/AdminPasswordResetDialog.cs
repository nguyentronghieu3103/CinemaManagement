using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Đặt lại mật khẩu cho tài khoản khác. Admin nhập lại mật khẩu đăng nhập của chính mình để xác thực,
/// rồi nhập mật khẩu mới theo đúng quy tắc (danh sách điều kiện sáng dần khi gõ).
/// </summary>
internal sealed partial class AdminPasswordResetDialog : Form
{
    internal AdminPasswordResetDialog(string loginName)
    {
        InitializeComponent();
        lblAccount.Text = $"Đặt lại mật khẩu cho tài khoản \"{loginName}\".";
        AdminUi.WireReveal(current, showCurrent);
        AdminUi.WireReveal(newPassword, showNewPassword);
        AdminUi.WireReveal(confirm, showConfirm);

        current.TextChanged += (_, _) => { AdminUi.SetError(errCurrent, null); UpdateRules(); };
        newPassword.TextChanged += (_, _) => { AdminUi.SetError(errNew, null); AdminUi.SetError(errConfirm, null); UpdateRules(); };
        confirm.TextChanged += (_, _) => { AdminUi.SetError(errConfirm, null); UpdateRules(); };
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
            AdminUi.SetError(errCurrent, "Vui lòng nhập mật khẩu Admin hiện tại để xác thực.");
            valid = false;
        }
        else
            AdminUi.SetError(errCurrent, null);

        string value = newPassword.Text;
        if (string.IsNullOrEmpty(value))
        {
            AdminUi.SetError(errNew, "Vui lòng nhập mật khẩu mới.");
            valid = false;
        }
        else if (!InternalPasswordRules.IsValid(value))
        {
            AdminUi.SetError(errNew, InternalPasswordRules.ErrorMessage);
            valid = false;
        }
        else
            AdminUi.SetError(errNew, null);

        if (string.IsNullOrEmpty(confirm.Text) || confirm.Text != value)
        {
            AdminUi.SetError(errConfirm, "Mật khẩu nhập lại không khớp với mật khẩu mới.");
            valid = false;
        }
        else
            AdminUi.SetError(errConfirm, null);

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
