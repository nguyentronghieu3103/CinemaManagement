using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;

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
                var (user, error) = await authApi.LoginAsync(
                    new InternalLoginRequest(username, password), cancellation.Token);
                if (IsDisposed || !Visible)
                    return;

                txtPassword.Clear();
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

        private void BtnExit_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private void picLogo_Click(object sender, EventArgs e)
        {

        }
    }
}
