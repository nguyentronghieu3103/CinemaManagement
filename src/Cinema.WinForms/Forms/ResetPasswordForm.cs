using System.Net;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Forms;

public partial class ResetPasswordForm : Form
{
    public ResetPasswordForm()
    {
        InitializeComponent();
    }

    internal ResetPasswordForm(InternalAuthApiClient authApi, string resetToken) : this()
    {
        var request = new PasswordResetDialogRequest(this, message, passwordInput, confirmationInput, saveButton, backButton);
        saveButton.Click += async (_, _) => await request.RunAsync(async ct =>
        {
            var password = passwordInput.Text;
            if (password.Length < 12 || string.IsNullOrWhiteSpace(password))
            {
                request.ShowError("Vui lòng nhập mật khẩu có ít nhất 12 ký tự.");
                return;
            }

            if (password != confirmationInput.Text)
            {
                request.ShowError("Hai ô mật khẩu chưa khớp.");
                return;
            }

            var status = await authApi.CompletePasswordResetAsync(resetToken, password, ct);
            if (ct.IsCancellationRequested) return;
            if (status == HttpStatusCode.NoContent)
            {
                passwordInput.Clear();
                confirmationInput.Clear();
                DialogResult = DialogResult.OK;
            }
            else
            {
                request.ShowError(status, "Không thể đặt lại mật khẩu. Hãy quay lại và yêu cầu mã mới.");
            }
        });
        Shown += (_, _) => passwordInput.Focus();
    }
}
