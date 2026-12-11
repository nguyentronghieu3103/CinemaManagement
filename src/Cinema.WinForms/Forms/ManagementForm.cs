using System;
using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Admin;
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
        private readonly int userId;

        public ManagementForm()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal ManagementForm(InternalUser user, InternalPosApiClient posApi, Action<Form> requestLogout) : this()
        {
            this.posApi = posApi;
            managerApi = posApi.CreateManagerClient();
            userId = user.UserAccountId;
            if (user.RoleCode == "Admin")
                AddAdminMenu();
            lblStatusLeft.Text = $"Tài khoản: {user.DisplayName}";
            var logout = new ToolStripStatusLabel("Đăng xuất") { IsLink = true };
            logout.Click += (_, _) => requestLogout(this);
            statusStrip.Items.Add(logout);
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
            topbar.Resize += (_, __) => { lblBell.Left = topbar.Width - 70; lblBadge.Left = topbar.Width - 48; };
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
                5 => new UcCustomerLoyalty(),
                6 => new UcAdminConsole(),
                _ => new UcDashboard()
            };
            ShowView(view, menuButtons[index]);
        }

        // The admin view is intentionally frontend-only; no administration API exists yet.
        private void AddAdminMenu()
        {
            var adminButton = new Button
            {
                Name = "btnMenuAdmin",
                Text = "  7. Quản trị hệ thống",
                Location = new Point(0, 296),
                Size = new Size(250, 46),
                Padding = new Padding(18, 0, 0, 0),
                BackColor = UiTheme.SidebarBg,
                ForeColor = UiTheme.SidebarText,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleLeft,
                UseVisualStyleBackColor = false
            };
            adminButton.FlatAppearance.BorderSize = 0;
            adminButton.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            adminButton.Click += (_, _) => MenuClick(6);
            adminButton.Paint += PaintActiveMenuStripe;
            menuPanel.Controls.Add(adminButton);
            menuButtons = [.. menuButtons, adminButton];
        }

        private void ShowView(UserControl view, Button menuBtn)
        {
            if (view is UcDashboard dashboard)
                dashboard.RefundQueueRequested += OpenApprovalQueue;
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

        private void OpenApprovalQueue()
        {
            if (posApi is null)
                return;
            using var f = new FrmApprovalQueue(posApi, userId);
            f.ShowDialog(this);
        }
    }
}
