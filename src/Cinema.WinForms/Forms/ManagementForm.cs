using System;
using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Accounts;
using Cinema.WinForms.Features.AuditoriumManagement;
using Cinema.WinForms.Features.Inventory;
using Cinema.WinForms.Features.Members;
using Cinema.WinForms.Features.Monitoring;
using Cinema.WinForms.Features.MovieManagement;
using Cinema.WinForms.Features.Payments;
using Cinema.WinForms.Features.Refunds;
using Cinema.WinForms.Features.Reports;
using Cinema.WinForms.Features.Settings;
using Cinema.WinForms.Features.Shifts;
using Cinema.WinForms.Features.ShowtimeManagement;

namespace Cinema.WinForms.Forms
{
    /// <summary>Cửa sổ chính của Quản lý: menu chia nhóm ở thanh bên, mỗi mục mở một màn hình trong Features.</summary>
    public partial class ManagementForm : Form
    {
        private Button? activeMenuBtn;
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

        /// <summary>Chỉ dùng cho Visual Studio Designer.</summary>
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
            WireMenu();
            Navigate(btnDashboard, () => new UcDashboard(managerApi));
        }

        private void SetupRuntime()
        {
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

        /// <summary>Nút nào mở màn hình nào. Chữ, màu và vị trí của nút chỉnh trong cửa sổ Design.</summary>
        private (Button Button, Func<Control> Create)[] MenuDefinition() =>
        [
            (btnDashboard, () => new UcDashboard(managerApi!)),
            // PHIM & PHÒNG
            (btnMovies, () => CreateTabs(
                ("Phim", () => new MovieCatalogView(managerApi!)),
                ("Nhà phát hành", () => new DistributorsView(managerApi!)))),
            (btnAuditoriums, () => new AuditoriumsView(managerApi!)),
            (btnShowtimes, () => new UcScheduleCoordinator(managerApi!)),
            // VẬN HÀNH
            (btnConcessions, () => new UcFnBConcession(managerApi!)),
            (btnShifts, () => new UcShiftApproval(posApi!)),
            (btnMembers, () => new UcCustomerLoyalty(managerApi!, posApi)),
            (btnVnpay, () => new VnpayReconciliationView(managerApi!)),
            // HỆ THỐNG
            (btnAccounts, () => CreateTabs(
                ("Tài khoản", () => new AccountManagementView(managerApi!)),
                ("Phân quyền nhân viên", () => new EmployeePermissionsView(managerApi!)))),
            (btnSettings, () => CreateTabs(
                ("Thông tin rạp", CreateCinemaSettings),
                ("Chính sách rạp", () => new CinemaPolicyView(managerApi!)))),
            (btnLogs, () => CreateTabs(
                ("Hoạt động", () => new AuditLogView(managerApi!)),
                ("Lỗi hệ thống", () => new ErrorLogView(managerApi!))))
        ];

        private void WireMenu()
        {
            foreach (var (button, create) in MenuDefinition())
            {
                button.Click += (_, _) => Navigate(button, create);
                button.Paint += PaintActiveMenuStripe;
            }
        }

        private static TabControl CreateTabs(params (string Title, Func<Control> Create)[] pages)
        {
            var tabs = new TabControl { Padding = new Point(16, 6) };
            foreach (var page in pages)
                tabs.TabPages.Add(page.Title);

            // Chỉ tải khi mở lần đầu và giữ dữ liệu đang nhập khi đổi tab.
            void ShowSelectedPage()
            {
                if (tabs.SelectedTab is not { } page || page.Controls.Count > 0)
                    return;

                var view = pages[tabs.SelectedIndex].Create();
                view.Dock = DockStyle.Fill;
                page.Controls.Add(view);
            }

            tabs.SelectedIndexChanged += (_, _) => ShowSelectedPage();
            tabs.SelectedIndex = 0;
            ShowSelectedPage();
            return tabs;
        }

        private CinemaSettingsView CreateCinemaSettings()
        {
            var view = new CinemaSettingsView(managerApi!);
            view.BrandingChanged += ApplyBranding;
            return view;
        }

        /// <summary>Hiện ngay tên rạp và logo vừa lưu, không đợi lần mở lại cửa sổ.</summary>
        private void ApplyBranding(string cinemaName, Image? logo)
        {
            lblBrand.Text = cinemaName.ToUpperInvariant();
            Text = $"{cinemaName} · Quản lý rạp";
            if (logo is null)
                return;
            var old = picBrand.Image;
            picBrand.Image = logo;
            old?.Dispose();
        }

        private void Navigate(Button menuBtn, Func<Control> create)
        {
            // Bấm lại mục đang mở thì giữ nguyên dữ liệu đang nhập; riêng dashboard thì tải số liệu mới.
            if (menuBtn == activeMenuBtn && menuBtn != btnDashboard)
                return;

            var view = create();
            if (view is UcDashboard dashboard)
            {
                dashboard.RefundQueueRequested += OpenApprovalQueue;
                // Chuông chỉ lấy số từ API duyệt hoàn.
                dashboard.PendingRefundsChanged += async _ => await (refunds?.RefreshAsync() ?? Task.CompletedTask);
            }
            if (contentHost.Controls.Count > 0)
            {
                contentHost.Controls[0].Dispose();
            }

            view.Dock = DockStyle.Fill;
            contentHost.Controls.Add(view);
            _ = refunds?.RefreshAsync();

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
    }
}
