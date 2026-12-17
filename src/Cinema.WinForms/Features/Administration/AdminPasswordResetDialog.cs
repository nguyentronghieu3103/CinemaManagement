using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Đặt lại mật khẩu cho tài khoản khác. Admin nhập lại mật khẩu đăng nhập của chính mình để xác thực,
/// rồi nhập mật khẩu mới theo đúng quy tắc (danh sách điều kiện sáng dần khi gõ).
/// </summary>
internal sealed class AdminPasswordResetDialog : Form
{
    private readonly TextBox current = new() { PlaceholderText = "Mật khẩu bạn dùng để đăng nhập tài khoản Admin" };
    private readonly TextBox newPassword = new() { PlaceholderText = "Mật khẩu mới cho tài khoản này" };
    private readonly TextBox confirm = new() { PlaceholderText = "Nhập lại mật khẩu mới" };
    private readonly CheckBox mustChange = new() { Text = "Bắt buộc đổi mật khẩu ở lần đăng nhập tới", Checked = true, AutoSize = true };
    private readonly Label ruleLength = Rule("Ít nhất 12 ký tự");
    private readonly Label ruleUpper = Rule("Có chữ in hoa (A–Z)");
    private readonly Label ruleLower = Rule("Có chữ thường (a–z)");
    private readonly Label ruleDigit = Rule("Có chữ số (0–9)");
    private readonly Label ruleMatch = Rule("Nhập lại khớp mật khẩu mới");
    private readonly Label errCurrent = AdminUi.ErrorLabel();
    private readonly Label errNew = AdminUi.ErrorLabel();
    private readonly Label errConfirm = AdminUi.ErrorLabel();
    private readonly Button ok = AdminUi.Sized(UiTheme.PrimaryButton("Đặt lại"), 110);

    internal AdminPasswordResetDialog(string loginName)
    {
        Text = "Đặt lại mật khẩu";
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(460, 520);
        Padding = new Padding(22, 18, 22, 18);

        var fields = AdminUi.FieldStack();
        fields.Controls.Add(new Label
        {
            Text = $"Đặt lại mật khẩu cho tài khoản \"{loginName}\".", AutoSize = true, Font = UiTheme.H3,
            Margin = new Padding(0, 0, 0, 6), UseMnemonic = false
        });
        AdminUi.AddField(fields, "1. Mật khẩu của bạn (Admin đang đăng nhập)", AdminUi.WithReveal(current));
        fields.Controls.Add(errCurrent);
        AdminUi.AddField(fields, "2. Mật khẩu mới", AdminUi.WithReveal(newPassword));
        fields.Controls.Add(errNew);
        AdminUi.AddField(fields, "3. Nhập lại mật khẩu mới", AdminUi.WithReveal(confirm));
        fields.Controls.Add(errConfirm);
        foreach (var rule in new[] { ruleLength, ruleUpper, ruleLower, ruleDigit, ruleMatch })
            fields.Controls.Add(rule);
        mustChange.Margin = new Padding(0, 10, 0, 0);
        fields.Controls.Add(mustChange);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft };
        var cancel = AdminUi.Sized(UiTheme.SecondaryButton("Hủy"), 90);
        cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.AddRange([ok, cancel]);

        Controls.Add(fields);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;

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
        bool strong = value.Length is >= 12 and <= 128 && value.Any(char.IsUpper) && value.Any(char.IsLower) && value.Any(char.IsDigit);
        if (string.IsNullOrEmpty(value))
        {
            AdminUi.SetError(errNew, "Vui lòng nhập mật khẩu mới.");
            valid = false;
        }
        else if (!strong)
        {
            AdminUi.SetError(errNew, "Mật khẩu mới phải từ 12–128 ký tự, gồm chữ hoa, chữ thường và số.");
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

    private static Label Rule(string text) => new()
    {
        Text = "• " + text, Tag = text, AutoSize = true, Font = UiTheme.Small, ForeColor = UiTheme.TextMuted,
        Margin = new Padding(0, 4, 0, 0)
    };
}
