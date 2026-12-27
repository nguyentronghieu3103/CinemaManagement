using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Administration;
using Cinema.WinForms.Features.Refunds;
using Cinema.WinForms.Features.Shifts;

namespace Cinema.WinForms.Forms
{
    /// <summary>
    /// Khung chính của role Admin (tách riêng khỏi ManagementForm của Quản lý), theo mockup BTL:
    /// sidebar 12 mục chia 5 nhóm, mỗi mục là một UserControl trong Features/Administration.
    /// </summary>
    public partial class AdminForm : Form
    {
        private sealed record AdminMenuItem(string Text, Func<UserControl> Create);

        private readonly InternalAdminApiClient? adminApi;
        private readonly InternalManagerApiClient? managerApi;
        private readonly InternalPosApiClient? posApi;
        private readonly PendingRefundMonitor? refunds;
        private readonly int userId;
        private readonly Button btnRefunds = MenuButton(RefundMenuText);
        private readonly List<Button> menuButtons = [];
        private readonly Button btnLogout = new()
        {
            Text = "⏻  Đăng xuất", Size = new Size(124, 34), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = UiTheme.CardBg, ForeColor = UiTheme.Danger, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        private Button? activeMenuBtn;
        private const string RefundMenuText = "Duyệt hoàn tiền";

        /// <summary>Chỉ dùng cho Visual Studio Designer.</summary>
        public AdminForm()
        {
            InitializeComponent();
            lblTitle.UseMnemonic = false;
            lblBrand.UseMnemonic = false;
            // Nút Đăng xuất dễ thấy thay cho liên kết chữ nhỏ.
            lnkLogout.Visible = false;
            btnLogout.FlatAppearance.BorderColor = UiTheme.Danger;
            btnLogout.Left = topbar.ClientSize.Width - btnLogout.Width - 16;
            topbar.Controls.Add(btnLogout);
            lblClock.Left = btnLogout.Left - lblClock.Width - 8;
            lblUser.Left = lblClock.Left - lblUser.Width - 8;
            topbar.Layout += (_, _) =>
            {
                int height = topbar.ClientSize.Height;
                btnLogout.Top = (height - btnLogout.Height) / 2;
                lblClock.Top = (height - lblClock.Height) / 2;
                lblUser.Top = (height - lblUser.Height) / 2;
            };
            topbar.PerformLayout();
            clockTimer.Tick += (_, _) => lblClock.Text = DateTime.Now.ToString("HH:mm:ss");
            topbar.Paint += (_, e) =>
            {
                using var border = new Pen(UiTheme.Border);
                e.Graphics.DrawLine(border, 0, topbar.ClientSize.Height - 1, topbar.ClientSize.Width, topbar.ClientSize.Height - 1);
            };
            LoadStorylineLogo();
        }

        internal AdminForm(InternalUser user, InternalPosApiClient posApi, Action<Form> requestLogout) : this()
        {
            this.posApi = posApi;
            userId = user.UserAccountId;
            adminApi = posApi.CreateAdminClient();
            managerApi = posApi.CreateManagerClient();
            lblUser.Text = $"{user.DisplayName} • ADMIN";
            lblStatusLeft.Text = $"Tài khoản: {user.DisplayName} (Admin)";
            lnkLogout.LinkClicked += (_, _) => requestLogout(this);
            btnLogout.Click += (_, _) => requestLogout(this);
            Load += async (_, _) => await LoadBrandingAsync();
            btnRefunds.Click += (_, _) => OpenApprovalQueue();
            refunds = new PendingRefundMonitor(posApi, count =>
                btnRefunds.Text = "  " + RefundMenuText + (count > 0 ? $" ({count})" : ""));
            FormClosed += (_, _) => refunds.Dispose();
            _ = refunds.RefreshAsync();

            var first = BuildMenu();
            lblClock.Text = DateTime.Now.ToString("HH:mm:ss");
            clockTimer.Start();
            // Không dùng PerformClick: form chưa hiện nên nút chưa "CanSelect" và click bị bỏ qua.
            if (first is { } start)
                Navigate(start.Button, start.Item);
        }

        /// <summary>Sidebar theo sơ đồ chức năng Admin: Tài khoản · Danh mục · Cấu hình · Giám sát · Cơ sở dữ liệu.</summary>
        private (string Group, AdminMenuItem[] Items)[] MenuDefinition() =>
        [
            ("TÀI KHOẢN",
            [
                new("Quản lý tài khoản", () => new AccountManagementView(adminApi!)),
                new("Phân quyền", () => new RolePermissionsView(adminApi!))
            ]),
            ("DANH MỤC",
            [
                new("Danh mục phim", () => new MovieCatalogView(adminApi!)),
                new("Nhà phát hành", () => new DistributorsView(adminApi!)),
                new("Phòng chiếu", () => new AuditoriumsView(adminApi!, managerApi!))
            ]),
            ("CẤU HÌNH",
            [
                new("Cấu hình rạp", () =>
                {
                    var view = new CinemaSettingsView(adminApi!);
                    view.BrandingChanged += ApplyBranding;
                    return view;
                }),
                new("Chính sách rạp", () => new CinemaPolicyView(adminApi!)),
                new("Hệ thống & API", () => new SystemIntegrationsView(adminApi!))
            ]),
            ("GIÁM SÁT",
            [
                new("Nhật ký lỗi", () => new ErrorLogView(adminApi!)),
                new("Nhật ký hoạt động", () => new AuditLogView(adminApi!)),
                new("Duyệt ca", () => new UcShiftApproval(posApi!)),
                new("Đối soát VNPAY", () => new VnpayReconciliationView(adminApi!)),
                new("Đối soát đơn Web cũ", () => new VnpayReconciliationView(adminApi!, legacy: true))
            ]),
            ("CƠ SỞ DỮ LIỆU",
            [
                new("Sao lưu & phục hồi", () => new BackupRestoreView(adminApi!)),
                new("Bảo trì dữ liệu", () => new DataMaintenanceView(adminApi!))
            ])
        ];

        private (Button Button, AdminMenuItem Item)? BuildMenu()
        {
            (Button Button, AdminMenuItem Item)? first = null;
            menuPanel.SuspendLayout();
            foreach (var (group, items) in MenuDefinition())
            {
                menuPanel.Controls.Add(new Label
                {
                    Text = group, AutoSize = false, Size = new Size(250, 30), Margin = Padding.Empty,
                    Padding = new Padding(18, 10, 0, 0), Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    ForeColor = UiTheme.TextMuted, BackColor = UiTheme.SidebarBg
                });
                foreach (var item in items)
                {
                    var button = MenuButton(item.Text);
                    button.Click += (_, _) => Navigate(button, item);
                    menuButtons.Add(button);
                    menuPanel.Controls.Add(button);
                    first ??= (button, item);
                }
                if (group == "GIÁM SÁT")
                    menuPanel.Controls.Add(btnRefunds);
            }
            menuPanel.ResumeLayout();
            return first;
        }

        /// <summary>Admin là người duyệt thứ hai khi khoản hoàn do chính Quản lý tạo ra.</summary>
        private void OpenApprovalQueue()
        {
            if (posApi is null)
                return;
            using (var queue = new FrmApprovalQueue(posApi, userId))
                queue.ShowDialog(this);
            _ = refunds?.RefreshAsync();
        }

        private static Button MenuButton(string text)
        {
            var button = new Button
            {
                Text = "  " + text.Replace("&", "&&"),
                Size = new Size(250, 40),
                Margin = Padding.Empty,
                Padding = new Padding(18, 0, 0, 0),
                BackColor = UiTheme.SidebarBg,
                ForeColor = UiTheme.SidebarText,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleLeft,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            return button;
        }

        private void Navigate(Button button, AdminMenuItem item)
        {
            if (button == activeMenuBtn)
                return;

            var view = item.Create();
            view.Dock = DockStyle.Fill;
            if (contentHost.Controls.Count > 0)
            {
                var old = contentHost.Controls[0];
                contentHost.Controls.Remove(old);
                old.Dispose();
            }
            contentHost.Controls.Add(view);
            lblTitle.Text = item.Text;

            if (activeMenuBtn is not null)
            {
                activeMenuBtn.BackColor = UiTheme.SidebarBg;
                activeMenuBtn.ForeColor = UiTheme.SidebarText;
                activeMenuBtn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
                activeMenuBtn.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
                activeMenuBtn.Invalidate();
            }

            activeMenuBtn = button;
            button.BackColor = UiTheme.SidebarActive;
            button.ForeColor = UiTheme.CardBg;
            button.FlatAppearance.MouseOverBackColor = UiTheme.SidebarActive;
            button.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            button.Invalidate();
        }

        /// <summary>Thanh bên hiện tên rạp và logo Admin đã cấu hình (nếu có).</summary>
        private async Task LoadBrandingAsync()
        {
            if (adminApi is null)
                return;
            try
            {
                var settings = await adminApi.GetSettingsAsync(CancellationToken.None);
                byte[]? logo = await adminApi.GetLogoAsync(CancellationToken.None);
                Image? image = null;
                if (logo is not null)
                {
                    using var stream = new MemoryStream(logo);
                    using var source = Image.FromStream(stream);
                    image = new Bitmap(source);
                }
                ApplyBranding(settings.CinemaName, image);
            }
            catch (Exception ex) when (ex is HttpRequestException or PosPaymentApiException or System.Text.Json.JsonException
                                           or ArgumentException or OperationCanceledException)
            {
                // Không tải được thì giữ logo và tên mặc định.
            }
        }

        private void ApplyBranding(string cinemaName, Image? logo)
        {
            if (IsDisposed)
                return;
            if (!string.IsNullOrWhiteSpace(cinemaName))
            {
                string name = cinemaName.Trim();
                lblBrand.Text = name.ToUpperInvariant();
                Text = $"{name} · Quản trị hệ thống";
            }
            if (logo is not null)
            {
                var old = picBrand.Image;
                picBrand.Image = logo;
                old?.Dispose();
            }
        }

        private void LoadStorylineLogo()
        {
            try
            {
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "storyline_logo.png");
                if (!File.Exists(logoPath))
                    return;
                using var temp = Image.FromFile(logoPath);
                picBrand.Image = new Bitmap(temp);
            }
            catch (Exception ex) when (ex is IOException or OutOfMemoryException or UnauthorizedAccessException)
            {
                // Thiếu logo không ảnh hưởng chức năng.
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            clockTimer.Stop();
            base.OnFormClosed(e);
        }
    }
}
