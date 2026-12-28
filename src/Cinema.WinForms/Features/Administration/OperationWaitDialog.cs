using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Cửa sổ chờ khi chạy việc lâu (sao lưu, phục hồi), không cho đóng giữa chừng.</summary>
internal sealed partial class OperationWaitDialog : Form
{
    internal OperationWaitDialog(string title)
    {
        InitializeComponent();
        ControlBox = false;
        Text = title;
        KeyDown += (_, e) => e.Handled = e is { Alt: true, KeyCode: Keys.F4 };
    }

    internal void ShowMessage(string text) => message.Text = text;
}
