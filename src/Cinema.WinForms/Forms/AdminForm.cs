using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Administration;
using Cinema.WinForms.Features.Refunds;

namespace Cinema.WinForms.Forms
{
    /// <summary>
    /// Khung chính của role Admin (tách riêng khỏi ManagementForm của Quản lý), theo mockup BTL:
    /// sidebar chia 4 nhóm (kéo thả trong Design), mỗi mục mở một UserControl trong Features/Administration.
    /// </summary>
    public partial class AdminForm : Form
    {
        private readonly InternalAdminApiClient? adminApi;
        private readonly InternalManagerApiClient? managerApi;
        private readonly InternalPosApiClient? posApi;
        private readonly PendingRefundMonitor? refunds;
        private readonly int userId;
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
            btnLogout.Click += (_, _) => requestLogout(this);
            Load += async (_, _) => await LoadBrandingAsync();
            btnRefunds.Click += (_, _) => OpenApprovalQueue();
            refunds = new PendingRefundMonitor(posApi, count =>
                btnRefunds.Text = "  " + RefundMenuText + (count > 0 ? $" ({count})" : ""));
            FormClosed += (_, _) => refunds.Dispose();
            _ = refunds.RefreshAsync();

            var first = WireMenu();
            lblClock.Text = DateTime.Now.ToString("HH:mm:ss");
            clockTimer.Start();
            // Không dùng PerformClick: form chưa hiện nên nút chưa "CanSelect" và click bị bỏ qua.
            Navigate(first.Button, first.Create);
        }

        /// <summary>Nút nào mở màn hình nào. Chữ, màu và vị trí của nút chỉnh trong cửa sổ Design.</summary>
        private (Button Button, Func<Control> Create)[] MenuDefinition() =>
        [
            // TÀI KHOẢN
            (btnAccounts, () => CreateTabs(
                ("Tài khoản", () => new AccountManagementView(adminApi!)),
                ("Phân quyền", () => new RolePermissionsView(adminApi!)))),
            // DANH MỤC
            (btnMovies, () => new MovieCatalogView(adminApi!)),
            (btnDistributors, () => new DistributorsView(adminApi!)),
            (btnAuditoriums, () => new AuditoriumsView(adminApi!, managerApi!)),
            // CẤU HÌNH
            (btnCinemaSettings, () => CreateTabs(
                ("Thông tin rạp", CreateCinemaSettings),
                ("Chính sách rạp", () => new CinemaPolicyView(adminApi!)))),
            // GIÁM SÁT (btnRefunds mở cửa sổ riêng)
            (btnAuditLog, () => new AuditLogView(adminApi!)),
            (btnVnpay, () => new VnpayReconciliationView(adminApi!))
        ];

        private CinemaSettingsView CreateCinemaSettings()
        {
            var view = new CinemaSettingsView(adminApi!);
            view.BrandingChanged += ApplyBranding;
            return view;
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

        /// <summary>Gắn sự kiện bấm cho các nút menu, trả về mục mở đầu tiên sau khi đăng nhập.</summary>
        private (Button Button, Func<Control> Create) WireMenu()
        {
            var menu = MenuDefinition();
            foreach (var (button, create) in menu)
                button.Click += (_, _) => Navigate(button, create);
            return menu[0];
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

        private void Navigate(Button button, Func<Control> create)
        {
            if (button == activeMenuBtn)
                return;

            var view = create();
            view.Dock = DockStyle.Fill;
            if (contentHost.Controls.Count > 0)
            {
                var old = contentHost.Controls[0];
                contentHost.Controls.Remove(old);
                old.Dispose();
            }
            contentHost.Controls.Add(view);
            lblTitle.Text = button.Text.Trim().Replace("&&", "&");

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
