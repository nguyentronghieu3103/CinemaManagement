using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Forms;

/// <summary>Đăng nhập lại ngay trên màn hình đang làm khi phiên hết hạn, giữ nguyên dữ liệu đang nhập dở.</summary>
internal sealed partial class SessionExpiredForm : Form
{
    private readonly InternalAuthApiClient auth;
    private readonly InternalUser user;
    private readonly string loginName;
    private readonly CancellationTokenSource lifetime = new();

    private SessionExpiredForm(InternalAuthApiClient auth, InternalUser user)
    {
        InitializeComponent();
        ControlBox = false;
        this.auth = auth;
        this.user = user;
        loginName = auth.LoginName;
        owner.Text = $"Tài khoản của {user.DisplayName}";
        account.Text = loginName;
        login.Click += async (_, _) => await LoginAsync();
        ActiveControl = password;
        FormClosed += (_, _) => lifetime.Cancel();
    }

    /// <summary>Gắn vào màn hình làm việc: phiên hết thì hiện cửa sổ này, chọn Đăng xuất thì gọi signOut.</summary>
    internal static void Attach(InternalAuthApiClient auth, InternalUser user, Form workspace, Action signOut)
    {
        bool ended = false;
        auth.SetRelogin(() =>
        {
            var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                workspace.BeginInvoke(() =>
                {
                    bool renewed = false;
                    try
                    {
                        if (ended || workspace.IsDisposed)
                            return;
                        using var form = new SessionExpiredForm(auth, user);
                        renewed = form.ShowDialog(TopWindow(workspace)) == DialogResult.OK;
                        if (!renewed)
                        {
                            ended = true;
                            CloseWorkspace(workspace, signOut);
                        }
                    }
                    finally
                    {
                        answer.TrySetResult(renewed);
                    }
                });
            }
            catch (InvalidOperationException)
            {
                answer.TrySetResult(false); // Màn hình đã đóng.
            }
            return answer.Task;
        });
    }

    private static Form TopWindow(Form workspace) =>
        Application.OpenForms.Cast<Form>().LastOrDefault(form => form.Modal && form.Visible) ?? workspace;

    /// <summary>Đóng các cửa sổ con rồi đăng xuất. Màn hình đang bận thì thử lại khi thao tác dở kết thúc.</summary>
    private static void CloseWorkspace(Form workspace, Action signOut)
    {
        var retry = new System.Windows.Forms.Timer { Interval = 300 };
        void TryClose()
        {
            if (workspace.IsDisposed)
            {
                retry.Dispose();
                return;
            }
            foreach (var form in Application.OpenForms.Cast<Form>().Where(form => form.Modal).ToArray())
                form.DialogResult = DialogResult.Cancel;
            signOut();
        }
        retry.Tick += (_, _) => TryClose();
        retry.Start();
        TryClose();
    }

    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(account.Text))
        {
            error.Text = "Vui lòng nhập tên đăng nhập.";
            account.Focus();
            return;
        }
        if (password.TextLength == 0)
        {
            error.Text = "Vui lòng nhập mật khẩu.";
            password.Focus();
            return;
        }
        login.Enabled = logout.Enabled = false;
        account.ReadOnly = password.ReadOnly = true;
        error.Text = string.Empty;
        try
        {
            var (signedIn, mustChange, problem) = await auth.LoginWithStatusAsync(
                new InternalLoginRequest(account.Text.Trim(), password.Text), lifetime.Token);
            if (signedIn is null)
                error.Text = problem ?? "Chưa đăng nhập được.";
            else if (signedIn.UserAccountId != user.UserAccountId)
            {
                await auth.DiscardLoginAsync(loginName);
                error.Text = $"Đây là tài khoản của người khác. Nhập tài khoản của {user.DisplayName}, hoặc bấm Đăng xuất.";
            }
            else if (mustChange)
                error.Text = "Tài khoản cần đổi mật khẩu. Bấm Đăng xuất rồi đăng nhập lại để đổi.";
            else if (signedIn.RoleCode != user.RoleCode)
            {
                await auth.DiscardLoginAsync(loginName);
                error.Text = "Vai trò của tài khoản đã thay đổi. Bấm Đăng xuất rồi đăng nhập lại.";
            }
            else
                DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            error.Text = "Không kết nối được máy chủ. Hãy thử lại.";
        }
        finally
        {
            if (!IsDisposed && DialogResult != DialogResult.OK)
            {
                login.Enabled = logout.Enabled = true;
                account.ReadOnly = password.ReadOnly = false;
                password.Clear();
                password.Focus();
            }
        }
    }
}
