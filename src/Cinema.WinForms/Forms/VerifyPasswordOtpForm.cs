using System.Net;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Forms;

public partial class VerifyPasswordOtpForm : Form
{
    internal string? ResetToken { get; private set; }

    public VerifyPasswordOtpForm()
    {
        InitializeComponent();
    }

    internal VerifyPasswordOtpForm(InternalAuthApiClient authApi, string email) : this()
    {
        var request = new PasswordResetDialogRequest(this, message, otpInput, verifyButton, resendButton, backButton);
        verifyButton.Click += async (_, _) => await request.RunAsync(async ct =>
        {
            var otp = otpInput.Text.Trim();
            if (otp.Length != 6 || otp.Any(character => character is < '0' or > '9'))
            {
                request.ShowError("Vui lòng nhập mã OTP gồm 6 chữ số.");
                return;
            }

            var (status, token) = await authApi.VerifyPasswordResetAsync(email, otp, ct);
            if (ct.IsCancellationRequested) return;
            if (status == HttpStatusCode.OK && !string.IsNullOrEmpty(token))
            {
                ResetToken = token;
                otpInput.Clear();
                DialogResult = DialogResult.OK;
            }
            else
            {
                request.ShowError(status, "Mã không hợp lệ hoặc đã hết hạn. Bạn có thể yêu cầu mã mới.");
            }
        });
        resendButton.Click += async (_, _) => await request.RunAsync(async ct =>
        {
            var status = await authApi.RequestPasswordResetAsync(email, ct);
            if (ct.IsCancellationRequested) return;
            if (status == HttpStatusCode.Accepted)
            {
                otpInput.Clear();
                request.ShowStatus("Đã tiếp nhận yêu cầu gửi lại. Vui lòng kiểm tra email.");
            }
            else
            {
                request.ShowError(status, "Chưa thể gửi lại yêu cầu. Vui lòng thử lại.");
            }
        });
        Shown += (_, _) => otpInput.Focus();
    }

    private void otpInputLabel_Click(object sender, EventArgs e)
    {

    }
}
