using System.ComponentModel.DataAnnotations;
using System.Net;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Forms;

public partial class ForgotPasswordForm : Form
{
    public ForgotPasswordForm()
    {
        InitializeComponent();
    }

    private ForgotPasswordForm(InternalAuthApiClient authApi, string email) : this()
    {
        emailInput.Text = email;
        var request = new PasswordResetDialogRequest(this, message, emailInput, sendButton);
        sendButton.Click += async (_, _) => await request.RunAsync(async ct =>
        {
            var address = emailInput.Text.Trim();
            if (address.Length == 0 || !new EmailAddressAttribute().IsValid(address))
            {
                request.ShowError("Vui lòng nhập email hợp lệ.");
                return;
            }

            var status = await authApi.RequestPasswordResetAsync(address, ct);
            if (ct.IsCancellationRequested) return;
            if (status == HttpStatusCode.Accepted)
                DialogResult = DialogResult.OK;
            else
                request.ShowError(status, "Chưa thể gửi yêu cầu. Vui lòng thử lại.");
        });
        Shown += (_, _) => emailInput.Focus();
    }

    internal static bool RunRecovery(IWin32Window owner, InternalAuthApiClient authApi)
    {
        string email = string.Empty;
        while (true)
        {
            using var emailForm = new ForgotPasswordForm(authApi, email);
            if (emailForm.ShowDialog(owner) != DialogResult.OK)
                return false;

            email = emailForm.emailInput.Text.Trim();
            using var otpForm = new VerifyPasswordOtpForm(authApi, email);
            var verification = otpForm.ShowDialog(owner);
            if (verification == DialogResult.Retry)
                continue;
            if (verification != DialogResult.OK || otpForm.ResetToken is not { } token)
                return false;

            using var passwordForm = new ResetPasswordForm(authApi, token);
            var completion = passwordForm.ShowDialog(owner);
            if (completion != DialogResult.Retry)
                return completion == DialogResult.OK;
        }
    }
}
