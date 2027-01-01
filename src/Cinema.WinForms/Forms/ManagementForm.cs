using System;
using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Inventory;
using Cinema.WinForms.Features.Members;
using Cinema.WinForms.Features.MovieManagement;
using Cinema.WinForms.Features.Refunds;
using Cinema.WinForms.Features.Reports;
using Cinema.WinForms.Features.Shifts;
using Cinema.WinForms.Features.ShowtimeManagement;

namespace Cinema.WinForms.Forms
{
    public partial class ManagementForm : Form
    {
        private Button? activeMenuBtn;
        private Button[] menuButtons = Array.Empty<Button>();
        private readonly InternalPosApiClient? posApi;
        private readonly InternalManagerApiClient? managerApi;
        private readonly PendingRefundMonitor? refunds;
        private readonly int userId;
        private readonly Button logout = new()
        {
            Text = "⏻  Đăng xuất",
            Size = new Size(124, 34),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            BackColor = UiTheme.CardBg,
            ForeColor = UiTheme.Danger,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Visible = false
        };

        public ManagementForm()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal ManagementForm(InternalUser user, InternalPosApiClient posApi, Action<Form> requestLogout) : this()
        {
            this.posApi = posApi;
            CinemaBranding.RefreshNameOnActivation(this, lblBrand, "Quản lý rạp", posApi);
            CinemaBranding.RefreshLogoOnActivation(this, picBrand, posApi.GetLogoAsync);
            managerApi = posApi.CreateManagerClient();
            userId = user.UserAccountId;
            lblStatusLeft.Text = $"Tài khoản: {user.DisplayName}";
            logout.Click += (_, _) => requestLogout(this);
            logout.Show();
            refunds = new PendingRefundMonitor(posApi, ShowPendingRefunds);
            FormClosed += (_, _) => refunds.Dispose();
            MenuClick(0); // Dashboard có dữ liệu thật (SetupRuntime chạy trước khi có API client).
        }

        private void SetupRuntime()
        {
            menuButtons = new[] { btnMenu1, btnMenu2, btnMenu3, btnMenu4, btnMenu5, btnMenu6 };
            for (int i = 0; i < menuButtons.Length; i++)
            {
                int idx = i;
                menuButtons[i].Click += (_, __) => MenuClick(idx);
                menuButtons[i].Paint += PaintActiveMenuStripe;
            }

            topbar.Paint += (_, e) =>
            {
                using var border = new Pen(UiTheme.Border);
                e.Graphics.DrawLine(border, 0, topbar.ClientSize.Height - 1, topbar.ClientSize.Width, topbar.ClientSize.Height - 1);
            };
            logout.FlatAppearance.BorderColor = UiTheme.Danger;
            topbar.Controls.Add(logout);
            topbar.Layout += (_, _) =>
            {
                int height = topbar.ClientSize.Height;
                int right = topbar.ClientSize.Width - LogicalToDeviceUnits(24);
                lblTitle.Top = (height - lblTitle.Height) / 2;
                lblBell.Location = new Point(right - lblBell.Width, (height - lblBell.Height) / 2);
                lblBadge.Location = new Point(lblBell.Right - lblBadge.Width / 2, Math.Max(0, lblBell.Top - lblBadge.Height / 3));
                logout.Location = new Point(lblBell.Left - logout.Width - LogicalToDeviceUnits(20),
                    (height - logout.Height) / 2);
            };
            topbar.PerformLayout();
            lblBell.Click += (_, __) => OpenApprovalQueue();
            lblBadge.Hide();
            lblStatusTime.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

            // Z-order fix: in WinForms, higher index (back) docks first, index 0 (front) docks last.
            // Edge controls must dock first; Fill must dock last to occupy remaining space.
            statusStrip.Dock = DockStyle.Bottom;
            sidebar.Dock = DockStyle.Left;
            topbar.Dock = DockStyle.Top;
            contentHost.Dock = DockStyle.Fill;
            Controls.SetChildIndex(sidebar, 3);      // dock first
            Controls.SetChildIndex(topbar, 2);       // dock second
            Controls.SetChildIndex(statusStrip, 1);  // dock third
            Controls.SetChildIndex(contentHost, 0);  // Fill docks last (front)

            ShowView(new UcDashboard(), btnMenu1);
            LoadStorylineLogo();
        }

        private void LoadStorylineLogo()
        {
            try
            {
                string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "storyline_logo.png");
                if (System.IO.File.Exists(logoPath))
                {
                    using (var temp = Image.FromFile(logoPath))
                    {
                        picBrand.Image = new Bitmap(temp);
                        picBrand.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
            }
            catch { }
        }

        private void MenuClick(int index)
        {
            UserControl view = index switch
            {
                0 => managerApi is null ? new UcDashboard() : new UcDashboard(managerApi),
                1 => managerApi is null ? new UcMoviesAndHalls() : new UcMoviesAndHalls(managerApi),
                2 => managerApi is null ? new UcScheduleCoordinator() : new UcScheduleCoordinator(managerApi),
                3 => managerApi is null ? new UcFnBConcession() : new UcFnBConcession(managerApi),
                4 => posApi is null ? new UcShiftApproval() : new UcShiftApproval(posApi),
                5 => managerApi is null ? new UcCustomerLoyalty() : new UcCustomerLoyalty(managerApi, posApi),
                _ => new UcDashboard()
            };
            ShowView(view, menuButtons[index]);
            _ = refunds?.RefreshAsync();
        }

        private void ShowView(UserControl view, Button menuBtn)
        {
            if (view is UcDashboard dashboard)
            {
                dashboard.RefundQueueRequested += OpenApprovalQueue;
                // Chuông chỉ lấy số từ API duyệt hoàn, để tắt quyền thì không còn báo số.
                dashboard.PendingRefundsChanged += async _ => await (refunds?.RefreshAsync() ?? Task.CompletedTask);
            }
            if (contentHost.Controls.Count > 0)
            {
                contentHost.Controls[0].Dispose();
            }

            view.Dock = DockStyle.Fill;
            contentHost.Controls.Add(view);

            if (activeMenuBtn != null)
            {
                activeMenuBtn.BackColor = UiTheme.SidebarBg;
                activeMenuBtn.ForeColor = UiTheme.SidebarText;
                activeMenuBtn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
                activeMenuBtn.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            }

            activeMenuBtn = menuBtn;
            activeMenuBtn.BackColor = UiTheme.SidebarActive;
            activeMenuBtn.ForeColor = UiTheme.CardBg;
            activeMenuBtn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarActive;
            activeMenuBtn.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            activeMenuBtn.Invalidate();
        }

        private void PaintActiveMenuStripe(object? sender, PaintEventArgs e)
        {
            if (sender is Button button && button == activeMenuBtn)
            {
                using var accent = new SolidBrush(UiTheme.SidebarAccent);
                e.Graphics.FillRectangle(accent, 0, 0, button.LogicalToDeviceUnits(4), button.ClientSize.Height);
            }
        }

        private void ShowPendingRefunds(int count)
        {
            lblBadge.Text = count > 99 ? "99+" : count.ToString();
            lblBadge.Visible = count > 0;
        }

        private void OpenApprovalQueue()
        {
            if (posApi is null)
                return;
            using (var queue = new FrmApprovalQueue(posApi, userId))
                queue.ShowDialog(this);
            _ = refunds?.RefreshAsync();
            if (contentHost.Controls.Count > 0 && contentHost.Controls[0] is UcDashboard dashboard)
                _ = dashboard.ReloadAsync();
        }

        private void btnMenu3_Click(object sender, EventArgs e)
        {

        }
    }
}
