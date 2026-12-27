using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Forms;

/// <summary>Đăng nhập lại ngay trên màn hình đang làm khi phiên hết hạn, giữ nguyên dữ liệu đang nhập dở.</summary>
internal sealed class SessionExpiredForm : Form
{
    private readonly InternalAuthApiClient auth;
    private readonly InternalUser user;
    private readonly string loginName;
    private readonly CancellationTokenSource lifetime = new();
    private readonly TextBox account = new() { MaxLength = 100 };
    private readonly TextBox password = new() { UseSystemPasswordChar = true, MaxLength = 128 };
    private readonly Label error = new() { ForeColor = UiTheme.Danger };
    private readonly Button login = UiTheme.PrimaryButton("Đăng nhập");
    private readonly Button logout = UiTheme.SecondaryButton("Đăng xuất");

    private SessionExpiredForm(InternalAuthApiClient auth, InternalUser user)
    {
        this.auth = auth;
        this.user = user;
        loginName = auth.LoginName;
        Text = "Phiên đăng nhập đã hết";
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ControlBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 326);

        var note = new Label
        {
            Bounds = new Rectangle(20, 16, 380, 104),
            Text = "Phiên đăng nhập đã hết vì lâu không thao tác, hoặc tài khoản vừa được thay đổi. " +
                   "Nhập mật khẩu để làm tiếp, dữ liệu đang nhập dở vẫn còn. Nếu Admin vừa đổi tên đăng nhập, hãy nhập tên mới."
        };
        var owner = new Label { Text = $"Tài khoản của {user.DisplayName}", UseMnemonic = false, AutoEllipsis = true, Bounds = new Rectangle(20, 124, 380, 24), Font = UiTheme.H3 };
        account.SetBounds(20, 154, 380, 28);
        account.PlaceholderText = "Tên đăng nhập";
        account.Text = loginName;
        password.SetBounds(20, 190, 380, 28);
        password.PlaceholderText = "Mật khẩu";
        error.SetBounds(20, 224, 380, 40);
        login.SetBounds(170, 272, 110, 36);
        logout.SetBounds(290, 272, 110, 36);
        logout.DialogResult = DialogResult.Cancel;
        login.Click += async (_, _) => await LoginAsync();
        AcceptButton = login;
        Controls.AddRange([note, owner, account, password, error, login, logout]);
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
