using System.Text.Json;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Forms
{
    public partial class Form1 : Form
    {
        private readonly InternalAuthApiClient? authApi;

        internal InternalUser? SignedInUser { get; private set; }

        public Form1()
        {
            InitializeComponent();
            ActiveControl = txtUsername;
            LoadStorylineLogo();
        }

        private void LoadStorylineLogo()
        {
            try
            {
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "storyline_logo.png");
                if (File.Exists(logoPath))
                {
                    using (var temp = Image.FromFile(logoPath))
                    {
                        picLogo.Image = new Bitmap(temp);
                        picLogo.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
            }
            catch { }
        }

        internal Form1(InternalAuthApiClient authApi) : this()
        {
            this.authApi = authApi;
            CinemaBranding.RefreshLogoOnActivation(this, picLogo, authApi.GetLogoAsync);
        }

        private void CredentialFrame_Enter(object? sender, EventArgs e)
        {
            if (sender is Panel frame)
            {
                frame.BackColor = btnLogin.BackColor;
            }
        }

        private void CredentialFrame_Leave(object? sender, EventArgs e)
        {
            if (sender is Panel frame)
            {
                frame.BackColor = Color.FromArgb(203, 213, 225);
            }
        }

        private void InputSurface_Click(object? sender, EventArgs e)
        {
            if (sender is Panel surface && surface.GetNextControl(null, true) is TextBox input)
            {
                input.Focus();
            }
        }

        private async void BtnLogin_Click(object? sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            bool missingUsername = username.Length == 0;
            bool missingPassword = password.Length == 0;

            string usernameError = missingUsername ? "Vui lòng nhập tên đăng nhập." : string.Empty;
            string passwordError = missingPassword ? "Vui lòng nhập mật khẩu." : string.Empty;
            loginErrors.SetError(pnlUsername, usernameError);
            loginErrors.SetError(pnlPassword, passwordError);

            if (missingUsername || missingPassword)
            {
                lblError.Text = missingUsername ? usernameError : passwordError;
                (missingUsername ? txtUsername : txtPassword).Focus();
                return;
            }

            if (authApi is null || !btnLogin.Enabled)
                return;

            lblError.Text = string.Empty;
            btnLogin.Enabled = false;
            txtUsername.ReadOnly = true;
            txtPassword.ReadOnly = true;

            using var cancellation = new CancellationTokenSource();
            void CancelOnClose(object? sender, FormClosedEventArgs e) => cancellation.Cancel();
            FormClosed += CancelOnClose;

            try
            {
                var (user, mustChangePassword, error) = await authApi.LoginWithStatusAsync(
                    new InternalLoginRequest(username, password), cancellation.Token);
                if (IsDisposed || !Visible)
                    return;

                txtPassword.Clear();
                if (user is not null && mustChangePassword)
                {
                    var next = PromptMaskedNewPassword();
                    if (string.IsNullOrWhiteSpace(next))
                    {
                        lblError.ForeColor = Color.FromArgb(185, 28, 28);
                        lblError.Text = "Bạn cần đổi mật khẩu để tiếp tục.";
                        return;
                    }
                    var changed = await authApi.ChangePasswordAsync(password, next, cancellation.Token);
                    if (changed == System.Net.HttpStatusCode.NoContent)
                    {
                        lblError.ForeColor = Color.FromArgb(22, 101, 52);
                        lblError.Text = "Đổi mật khẩu thành công. Hãy đăng nhập lại bằng mật khẩu mới.";
                    }
                    else
                    {
                        lblError.ForeColor = Color.FromArgb(185, 28, 28);
                        lblError.Text = "Không thể đổi mật khẩu. Kiểm tra chính sách mật khẩu mới.";
                    }
                    return;
                }
                lblError.ForeColor = Color.FromArgb(185, 28, 28);
                if (user?.RoleCode is not ("Employee" or "Manager" or "Admin"))
                {
                    lblError.Text = error ?? "Máy chủ trả về tài khoản không hợp lệ.";
                    txtPassword.Focus();
                    return;
                }

                SignedInUser = user;
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
            {
                if (!IsDisposed && Visible && !cancellation.IsCancellationRequested)
                {
                    txtPassword.Clear();
                    lblError.Text = "Không thể hoàn tất đăng nhập với máy chủ.";
                }
            }
            finally
            {
                FormClosed -= CancelOnClose;
                if (!IsDisposed)
                {
                    btnLogin.Enabled = true;
                    txtUsername.ReadOnly = false;
                    txtPassword.ReadOnly = false;
                }
            }
        }

        private void Credentials_TextChanged(object? sender, EventArgs e)
        {
            if (sender is TextBox { Parent.Parent: Panel frame })
            {
                loginErrors.SetError(frame, string.Empty);
                lblError.Text = string.Empty;
            }
        }

        private void BtnTogglePassword_Click(object? sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
            btnTogglePassword.Text = txtPassword.UseSystemPasswordChar ? "Hiện" : "Ẩn";
            btnTogglePassword.AccessibleName = txtPassword.UseSystemPasswordChar ? "Hiện mật khẩu" : "Ẩn mật khẩu";
        }

        private void LnkForgotPassword_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
        {
            if (authApi is null || !btnLogin.Enabled)
                return;

            if (ForgotPasswordForm.RunRecovery(this, authApi))
            {
                txtPassword.Clear();
                MessageBox.Show(this, "Đã đặt lại mật khẩu. Vui lòng đăng nhập bằng mật khẩu mới.",
                    "Đặt lại mật khẩu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtUsername.Focus();
            }
        }

        private string? PromptMaskedNewPassword()
        {
            using var dialog = new Form
            {
                Text = "Đổi mật khẩu bắt buộc",
                ClientSize = new Size(430, 260),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.5F)
            };
            var lblHint = new Label
            {
                Text = "Đặt mật khẩu mới (12–128 ký tự, gồm chữ hoa, chữ thường và số):",
                Location = new Point(20, 16),
                Size = new Size(390, 38),
                ForeColor = Color.FromArgb(15, 23, 42)
            };
            var lblNew = new Label { Text = "Mật khẩu mới", Location = new Point(20, 58), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) };
            var txtNew = new TextBox { Location = new Point(20, 80), Width = 390, UseSystemPasswordChar = true };
            var lblConfirm = new Label { Text = "Nhập lại mật khẩu mới", Location = new Point(20, 114), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) };
            var txtConfirm = new TextBox { Location = new Point(20, 136), Width = 390, UseSystemPasswordChar = true };
            var lblMsg = new Label { Location = new Point(20, 170), Size = new Size(390, 24), ForeColor = Color.FromArgb(220, 38, 38), Font = new Font("Segoe UI", 8.5F) };
            var btnCancel = new Button { Text = "Hủy", Location = new Point(220, 206), Size = new Size(90, 34), DialogResult = DialogResult.Cancel };
            var btnOk = new Button { Text = "Xác nhận", Location = new Point(318, 206), Size = new Size(92, 34), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.Click += (_, _) =>
            {
                string pwd = txtNew.Text;
                if (!InternalPasswordRules.IsValid(pwd))
                {
                    lblMsg.Text = InternalPasswordRules.ErrorMessage;
                    return;
                }
                if (pwd != txtConfirm.Text)
                {
                    lblMsg.Text = "Mật khẩu nhập lại không khớp.";
                    return;
                }
                dialog.DialogResult = DialogResult.OK;
            };
            dialog.Controls.AddRange([lblHint, lblNew, txtNew, lblConfirm, txtConfirm, lblMsg, btnCancel, btnOk]);
            dialog.AcceptButton = btnOk;
            dialog.CancelButton = btnCancel;
            return dialog.ShowDialog(this) == DialogResult.OK ? txtNew.Text : null;
        }

        private void BtnExit_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private void picLogo_Click(object sender, EventArgs e)
        {

        }
    }
}
