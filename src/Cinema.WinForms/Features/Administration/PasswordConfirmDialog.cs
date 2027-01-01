namespace Cinema.WinForms.Features.Administration;

/// <summary>Nhập lại mật khẩu trước thao tác nhạy cảm. Mở bằng AdminUi.AskPassword.</summary>
internal sealed partial class PasswordConfirmDialog : Form
{
    internal PasswordConfirmDialog(string operation)
    {
        InitializeComponent();
        message.Text = operation + "\nNhập lại mật khẩu của bạn để xác nhận.";
        AdminUi.WireReveal(password, showPassword);
    }

    internal string Password => password.Text;
}
