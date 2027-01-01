using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>
/// Khung chung của mọi màn hình Admin: tiêu đề trang + ngày ở trên, vùng nội dung (Body) bên dưới.
/// Bố cục nằm trong các file .Designer.cs (sửa bằng cửa sổ Design). Lớp con nối sự kiện trong constructor và nạp dữ liệu trong LoadDataAsync (chạy một lần khi hiện).
/// </summary>
internal partial class AdminView : UserControl
{
    private bool loaded;
    private string pageTitle = "";

    // WinForms Designer tạo lớp cơ sở trước khi nạp giao diện kế thừa.
    public AdminView()
    {
        InitializeComponent();
        Dock = DockStyle.Fill;
        lblPageDate.Text = DateTime.Now.ToString("dd/MM/yyyy");
        PlaceDate();
        pageHeader.Resize += (_, _) => PlaceDate();
    }

    /// <summary>Tiêu đề trang, đặt được trong cửa sổ Properties; khi hiện luôn đổi sang chữ in hoa.</summary>
    [Category("Appearance"), DefaultValue(""), Description("Tiêu đề ở đầu màn hình Admin.")]
    public string PageTitle
    {
        get => pageTitle;
        set
        {
            pageTitle = value ?? "";
            lblPageTitle.Text = pageTitle.ToUpperInvariant();
        }
    }

    private void PlaceDate() => lblPageDate.Location = new Point(pageHeader.Width - lblPageDate.Width, 12);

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
