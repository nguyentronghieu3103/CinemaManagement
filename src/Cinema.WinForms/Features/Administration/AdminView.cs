using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Khung chung của mọi màn hình Admin: tiêu đề trang + ngày ở trên, vùng nội dung (Body) bên dưới.
/// Lớp con dựng giao diện trong constructor và nạp dữ liệu trong LoadDataAsync (chạy một lần khi hiện).
/// </summary>
internal class AdminView : UserControl
{
    private bool loaded;

    // WinForms Designer tạo lớp cơ sở trước khi nạp giao diện kế thừa.
    public AdminView() : this(string.Empty)
    {
    }

    protected AdminView(string title)
    {
        BackColor = UiTheme.MainBg;
        Dock = DockStyle.Fill;
        Font = UiTheme.Body;

        Body = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.MainBg };
        var header = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = UiTheme.MainBg };
        header.Controls.Add(new Label
        {
            Text = title.ToUpperInvariant(), Font = UiTheme.H2, ForeColor = UiTheme.TextMain, AutoSize = true,
            Location = new Point(0, 6), UseMnemonic = false
        });
        var date = new Label
        {
            Text = DateTime.Now.ToString("dd/MM/yyyy"), Font = UiTheme.Small, ForeColor = UiTheme.TextMuted,
            AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        header.Controls.Add(date);
        header.Resize += (_, _) => date.Location = new Point(header.Width - date.Width, 12);

        Controls.Add(Body);
        Controls.Add(header);
    }

    /// <summary>Vùng nội dung bên dưới tiêu đề.</summary>
    protected Panel Body { get; }

    /// <summary>Phím tắt F2 = nút lưu chính của màn hình (nếu có).</summary>
    protected Button? SaveShortcut { get; set; }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (loaded || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            return;
        loaded = true;
        await LoadDataAsync();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F2 && SaveShortcut is { Enabled: true, Visible: true } save)
        {
            save.PerformClick();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected virtual Task LoadDataAsync() => Task.CompletedTask;

    /// <summary>Gọi API an toàn: con trỏ chờ, bắt lỗi mạng/nghiệp vụ và hiện thông báo. Trả về false nếu thất bại.</summary>
    protected Task<bool> RunAsync(Func<Task> operation) => ManagerUi.RunAsync(this, operation);
}
