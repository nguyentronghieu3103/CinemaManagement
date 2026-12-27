using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Forms;

namespace Cinema.WinForms
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            string apiUrl = Environment.GetEnvironmentVariable("CINEMA_API_BASE_URL")
                ?? "https://localhost:7280/";
            if (!Uri.TryCreate(apiUrl.TrimEnd('/') + "/", UriKind.Absolute, out var apiAddress) ||
                apiAddress.Scheme != Uri.UriSchemeHttps)
            {
                MessageBox.Show("Địa chỉ API nội bộ phải là URL HTTPS hợp lệ.", "Đăng nhập nội bộ");
                return;
            }

            while (RunSession(apiAddress))
            {
            }
        }

        private static bool RunSession(Uri apiAddress)
        {
            using var auth = new InternalAuthApiClient(apiAddress);
            using var login = new Form1(auth);
            if (login.ShowDialog() != DialogResult.OK || login.SignedInUser is not { } user)
                return false;

            bool logoutRequested = false;
            void RequestLogout(Form form)
            {
                logoutRequested = true;
                form.Close();
            }

            using Form workspace = user.RoleCode switch
            {
                "Employee" => new MainForm(user, auth.CreatePosClient(), RequestLogout),
                "Manager" => new ManagementForm(user, auth.CreatePosClient(), RequestLogout),
                "Admin" => new AdminForm(user, auth.CreatePosClient(), RequestLogout),
                _ => throw new InvalidOperationException("Vai trò nội bộ không hợp lệ.")
            };

            SessionExpiredForm.Attach(auth, user, workspace, () =>
            {
                (workspace as MainForm)?.LeaveWithoutShiftQuestion();
                RequestLogout(workspace);
            });
            Application.Run(workspace);
            auth.SetRelogin(null);
            auth.LogoutAsync().GetAwaiter().GetResult();
            return logoutRequested;
        }
    }
}
