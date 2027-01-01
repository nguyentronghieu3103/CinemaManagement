using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Forms
{
    partial class AdminForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel sidebar;
        private System.Windows.Forms.Panel brand;
        private System.Windows.Forms.PictureBox picBrand;
        private System.Windows.Forms.Label lblBrand;
        private System.Windows.Forms.FlowLayoutPanel menuPanel;
        private System.Windows.Forms.Panel bottomBox;
        private System.Windows.Forms.Label lblBottomTitle;
        private System.Windows.Forms.Panel topbar;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.Label lblClock;
        private System.Windows.Forms.Panel contentHost;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusRight;
        private System.Windows.Forms.Timer clockTimer;
        private System.Windows.Forms.Label lblGroupAccount;
        private System.Windows.Forms.Button btnAccounts;
        private System.Windows.Forms.Label lblGroupCatalog;
        private System.Windows.Forms.Button btnMovies;
        private System.Windows.Forms.Button btnDistributors;
        private System.Windows.Forms.Button btnAuditoriums;
        private System.Windows.Forms.Label lblGroupConfig;
        private System.Windows.Forms.Button btnCinemaSettings;
        private System.Windows.Forms.Label lblGroupMonitor;
        private System.Windows.Forms.Button btnAuditLog;
        private System.Windows.Forms.Button btnVnpay;
        private System.Windows.Forms.Button btnRefunds;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.picBrand?.Image?.Dispose();
                this.components?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            sidebar = new Panel();
            menuPanel = new FlowLayoutPanel();
            bottomBox = new Panel();
            lblBottomTitle = new Label();
            brand = new Panel();
            lblBrand = new Label();
            picBrand = new PictureBox();
            topbar = new Panel();
            lblClock = new Label();
            lblUser = new Label();
            lblTitle = new Label();
            contentHost = new Panel();
            statusStrip = new StatusStrip();
            lblStatusRight = new ToolStripStatusLabel();
            clockTimer = new System.Windows.Forms.Timer(components);
            lblGroupAccount = new Label();
            btnAccounts = new Button();
            lblGroupCatalog = new Label();
            btnMovies = new Button();
            btnDistributors = new Button();
            btnAuditoriums = new Button();
            lblGroupConfig = new Label();
            btnCinemaSettings = new Button();
            lblGroupMonitor = new Label();
            btnAuditLog = new Button();
            btnVnpay = new Button();
            btnRefunds = new Button();
            sidebar.SuspendLayout();
            menuPanel.SuspendLayout();
            bottomBox.SuspendLayout();
            brand.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picBrand).BeginInit();
            topbar.SuspendLayout();
            statusStrip.SuspendLayout();
            SuspendLayout();
            // 
            // sidebar
            // 
            sidebar.BackColor = Color.FromArgb(30, 41, 59);
            sidebar.Controls.Add(menuPanel);
            sidebar.Controls.Add(bottomBox);
            sidebar.Controls.Add(brand);
            sidebar.Dock = DockStyle.Left;
            sidebar.Location = new Point(0, 0);
            sidebar.Name = "sidebar";
            sidebar.Size = new Size(250, 820);
            sidebar.TabIndex = 2;
            // 
            // menuPanel
            // 
            menuPanel.AutoScroll = true;
            menuPanel.Controls.Add(lblGroupAccount);
            menuPanel.Controls.Add(btnAccounts);
            menuPanel.Controls.Add(lblGroupCatalog);
            menuPanel.Controls.Add(btnMovies);
            menuPanel.Controls.Add(btnDistributors);
            menuPanel.Controls.Add(btnAuditoriums);
            menuPanel.Controls.Add(lblGroupConfig);
            menuPanel.Controls.Add(btnCinemaSettings);
            menuPanel.Controls.Add(lblGroupMonitor);
            menuPanel.Controls.Add(btnAuditLog);
            menuPanel.Controls.Add(btnRefunds);
            menuPanel.Controls.Add(btnVnpay);
            menuPanel.Dock = DockStyle.Fill;
            menuPanel.FlowDirection = FlowDirection.TopDown;
            menuPanel.Location = new Point(0, 70);
            menuPanel.Name = "menuPanel";
            menuPanel.Padding = new Padding(0, 4, 0, 8);
            menuPanel.Size = new Size(250, 676);
            menuPanel.TabIndex = 1;
            menuPanel.WrapContents = false;
            // 
            // lblGroupAccount
            // 
            lblGroupAccount.BackColor = UiTheme.SidebarBg;
            lblGroupAccount.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupAccount.ForeColor = UiTheme.TextMuted;
            lblGroupAccount.Location = new Point(0, 4);
            lblGroupAccount.Margin = new Padding(0);
            lblGroupAccount.Name = "lblGroupAccount";
            lblGroupAccount.Padding = new Padding(18, 10, 0, 0);
            lblGroupAccount.Size = new Size(250, 30);
            lblGroupAccount.TabIndex = 0;
            lblGroupAccount.Text = "TÀI KHOẢN";
            // 
            // btnAccounts
            // 
            btnAccounts.BackColor = UiTheme.SidebarBg;
            btnAccounts.Cursor = Cursors.Hand;
            btnAccounts.FlatAppearance.BorderSize = 0;
            btnAccounts.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnAccounts.FlatStyle = FlatStyle.Flat;
            btnAccounts.Font = new Font("Segoe UI", 10F);
            btnAccounts.ForeColor = UiTheme.SidebarText;
            btnAccounts.Location = new Point(0, 34);
            btnAccounts.Margin = new Padding(0);
            btnAccounts.Name = "btnAccounts";
            btnAccounts.Padding = new Padding(18, 0, 0, 0);
            btnAccounts.Size = new Size(250, 40);
            btnAccounts.TabIndex = 1;
            btnAccounts.Text = "  Tài khoản && phân quyền";
            btnAccounts.TextAlign = ContentAlignment.MiddleLeft;
            btnAccounts.UseVisualStyleBackColor = false;
            // 
            // lblGroupCatalog
            // 
            lblGroupCatalog.BackColor = UiTheme.SidebarBg;
            lblGroupCatalog.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupCatalog.ForeColor = UiTheme.TextMuted;
            lblGroupCatalog.Location = new Point(0, 74);
            lblGroupCatalog.Margin = new Padding(0);
            lblGroupCatalog.Name = "lblGroupCatalog";
            lblGroupCatalog.Padding = new Padding(18, 10, 0, 0);
            lblGroupCatalog.Size = new Size(250, 30);
            lblGroupCatalog.TabIndex = 2;
            lblGroupCatalog.Text = "DANH MỤC";
            // 
            // btnMovies
            // 
            btnMovies.BackColor = UiTheme.SidebarBg;
            btnMovies.Cursor = Cursors.Hand;
            btnMovies.FlatAppearance.BorderSize = 0;
            btnMovies.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnMovies.FlatStyle = FlatStyle.Flat;
            btnMovies.Font = new Font("Segoe UI", 10F);
            btnMovies.ForeColor = UiTheme.SidebarText;
            btnMovies.Location = new Point(0, 104);
            btnMovies.Margin = new Padding(0);
            btnMovies.Name = "btnMovies";
            btnMovies.Padding = new Padding(18, 0, 0, 0);
            btnMovies.Size = new Size(250, 40);
            btnMovies.TabIndex = 3;
            btnMovies.Text = "  Danh mục phim";
            btnMovies.TextAlign = ContentAlignment.MiddleLeft;
            btnMovies.UseVisualStyleBackColor = false;
            // 
            // btnDistributors
            // 
            btnDistributors.BackColor = UiTheme.SidebarBg;
            btnDistributors.Cursor = Cursors.Hand;
            btnDistributors.FlatAppearance.BorderSize = 0;
            btnDistributors.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnDistributors.FlatStyle = FlatStyle.Flat;
            btnDistributors.Font = new Font("Segoe UI", 10F);
            btnDistributors.ForeColor = UiTheme.SidebarText;
            btnDistributors.Location = new Point(0, 144);
            btnDistributors.Margin = new Padding(0);
            btnDistributors.Name = "btnDistributors";
            btnDistributors.Padding = new Padding(18, 0, 0, 0);
            btnDistributors.Size = new Size(250, 40);
            btnDistributors.TabIndex = 4;
            btnDistributors.Text = "  Nhà phát hành";
            btnDistributors.TextAlign = ContentAlignment.MiddleLeft;
            btnDistributors.UseVisualStyleBackColor = false;
            // 
            // btnAuditoriums
            // 
            btnAuditoriums.BackColor = UiTheme.SidebarBg;
            btnAuditoriums.Cursor = Cursors.Hand;
            btnAuditoriums.FlatAppearance.BorderSize = 0;
            btnAuditoriums.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnAuditoriums.FlatStyle = FlatStyle.Flat;
            btnAuditoriums.Font = new Font("Segoe UI", 10F);
            btnAuditoriums.ForeColor = UiTheme.SidebarText;
            btnAuditoriums.Location = new Point(0, 184);
            btnAuditoriums.Margin = new Padding(0);
            btnAuditoriums.Name = "btnAuditoriums";
            btnAuditoriums.Padding = new Padding(18, 0, 0, 0);
            btnAuditoriums.Size = new Size(250, 40);
            btnAuditoriums.TabIndex = 5;
            btnAuditoriums.Text = "  Phòng chiếu";
            btnAuditoriums.TextAlign = ContentAlignment.MiddleLeft;
            btnAuditoriums.UseVisualStyleBackColor = false;
            // 
            // lblGroupConfig
            // 
            lblGroupConfig.BackColor = UiTheme.SidebarBg;
            lblGroupConfig.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupConfig.ForeColor = UiTheme.TextMuted;
            lblGroupConfig.Location = new Point(0, 224);
            lblGroupConfig.Margin = new Padding(0);
            lblGroupConfig.Name = "lblGroupConfig";
            lblGroupConfig.Padding = new Padding(18, 10, 0, 0);
            lblGroupConfig.Size = new Size(250, 30);
            lblGroupConfig.TabIndex = 6;
            lblGroupConfig.Text = "CẤU HÌNH";
            // 
            // btnCinemaSettings
            // 
            btnCinemaSettings.BackColor = UiTheme.SidebarBg;
            btnCinemaSettings.Cursor = Cursors.Hand;
            btnCinemaSettings.FlatAppearance.BorderSize = 0;
            btnCinemaSettings.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnCinemaSettings.FlatStyle = FlatStyle.Flat;
            btnCinemaSettings.Font = new Font("Segoe UI", 10F);
            btnCinemaSettings.ForeColor = UiTheme.SidebarText;
            btnCinemaSettings.Location = new Point(0, 254);
            btnCinemaSettings.Margin = new Padding(0);
            btnCinemaSettings.Name = "btnCinemaSettings";
            btnCinemaSettings.Padding = new Padding(18, 0, 0, 0);
            btnCinemaSettings.Size = new Size(250, 40);
            btnCinemaSettings.TabIndex = 7;
            btnCinemaSettings.Text = "  Cấu hình rạp";
            btnCinemaSettings.TextAlign = ContentAlignment.MiddleLeft;
            btnCinemaSettings.UseVisualStyleBackColor = false;
            // 
            // lblGroupMonitor
            // 
            lblGroupMonitor.BackColor = UiTheme.SidebarBg;
            lblGroupMonitor.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupMonitor.ForeColor = UiTheme.TextMuted;
            lblGroupMonitor.Location = new Point(0, 294);
            lblGroupMonitor.Margin = new Padding(0);
            lblGroupMonitor.Name = "lblGroupMonitor";
            lblGroupMonitor.Padding = new Padding(18, 10, 0, 0);
            lblGroupMonitor.Size = new Size(250, 30);
            lblGroupMonitor.TabIndex = 8;
            lblGroupMonitor.Text = "GIÁM SÁT";
            // 
            // btnAuditLog
            // 
            btnAuditLog.BackColor = UiTheme.SidebarBg;
            btnAuditLog.Cursor = Cursors.Hand;
            btnAuditLog.FlatAppearance.BorderSize = 0;
            btnAuditLog.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnAuditLog.FlatStyle = FlatStyle.Flat;
            btnAuditLog.Font = new Font("Segoe UI", 10F);
            btnAuditLog.ForeColor = UiTheme.SidebarText;
            btnAuditLog.Location = new Point(0, 324);
            btnAuditLog.Margin = new Padding(0);
            btnAuditLog.Name = "btnAuditLog";
            btnAuditLog.Padding = new Padding(18, 0, 0, 0);
            btnAuditLog.Size = new Size(250, 40);
            btnAuditLog.TabIndex = 9;
            btnAuditLog.Text = "  Nhật ký hoạt động";
            btnAuditLog.TextAlign = ContentAlignment.MiddleLeft;
            btnAuditLog.UseVisualStyleBackColor = false;
            // 
            // btnVnpay
            // 
            btnVnpay.BackColor = UiTheme.SidebarBg;
            btnVnpay.Cursor = Cursors.Hand;
            btnVnpay.FlatAppearance.BorderSize = 0;
            btnVnpay.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnVnpay.FlatStyle = FlatStyle.Flat;
            btnVnpay.Font = new Font("Segoe UI", 10F);
            btnVnpay.ForeColor = UiTheme.SidebarText;
            btnVnpay.Location = new Point(0, 404);
            btnVnpay.Margin = new Padding(0);
            btnVnpay.Name = "btnVnpay";
            btnVnpay.Padding = new Padding(18, 0, 0, 0);
            btnVnpay.Size = new Size(250, 40);
            btnVnpay.TabIndex = 11;
            btnVnpay.Text = "  Đối soát VNPAY";
            btnVnpay.TextAlign = ContentAlignment.MiddleLeft;
            btnVnpay.UseVisualStyleBackColor = false;
            // 
            // btnRefunds
            // 
            btnRefunds.BackColor = UiTheme.SidebarBg;
            btnRefunds.Cursor = Cursors.Hand;
            btnRefunds.FlatAppearance.BorderSize = 0;
            btnRefunds.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            btnRefunds.FlatStyle = FlatStyle.Flat;
            btnRefunds.Font = new Font("Segoe UI", 10F);
            btnRefunds.ForeColor = UiTheme.SidebarText;
            btnRefunds.Location = new Point(0, 364);
            btnRefunds.Margin = new Padding(0);
            btnRefunds.Name = "btnRefunds";
            btnRefunds.Padding = new Padding(18, 0, 0, 0);
            btnRefunds.Size = new Size(250, 40);
            btnRefunds.TabIndex = 10;
            btnRefunds.Text = "  Duyệt hoàn tiền";
            btnRefunds.TextAlign = ContentAlignment.MiddleLeft;
            btnRefunds.UseVisualStyleBackColor = false;
            // 
            // bottomBox
            // 
            bottomBox.BackColor = Color.FromArgb(30, 41, 59);
            bottomBox.Controls.Add(lblBottomTitle);
            bottomBox.Dock = DockStyle.Bottom;
            bottomBox.Location = new Point(0, 746);
            bottomBox.Name = "bottomBox";
            bottomBox.Padding = new Padding(14, 10, 14, 10);
            bottomBox.Size = new Size(250, 74);
            bottomBox.TabIndex = 2;
            // 
            // lblBottomTitle
            // 
            lblBottomTitle.Dock = DockStyle.Top;
            lblBottomTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblBottomTitle.ForeColor = Color.White;
            lblBottomTitle.Location = new Point(14, 10);
            lblBottomTitle.Name = "lblBottomTitle";
            lblBottomTitle.Size = new Size(222, 24);
            lblBottomTitle.TabIndex = 0;
            lblBottomTitle.Text = "Quản trị hệ thống";
            // 
            // brand
            // 
            brand.BackColor = Color.FromArgb(30, 41, 59);
            brand.Controls.Add(lblBrand);
            brand.Controls.Add(picBrand);
            brand.Dock = DockStyle.Top;
            brand.Location = new Point(0, 0);
            brand.Name = "brand";
            brand.Size = new Size(250, 70);
            brand.TabIndex = 0;
            // 
            // lblBrand
            // 
            lblBrand.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            lblBrand.ForeColor = Color.FromArgb(241, 245, 249);
            lblBrand.Location = new Point(62, 12);
            lblBrand.Name = "lblBrand";
            lblBrand.Size = new Size(176, 46);
            lblBrand.TabIndex = 1;
            lblBrand.Text = "STORYLINE";
            lblBrand.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // picBrand
            // 
            picBrand.AccessibleName = "Logo STORYLINE";
            picBrand.Location = new Point(14, 12);
            picBrand.Name = "picBrand";
            picBrand.Size = new Size(46, 46);
            picBrand.SizeMode = PictureBoxSizeMode.Zoom;
            picBrand.TabIndex = 0;
            picBrand.TabStop = false;
            // 
            // topbar
            // 
            topbar.BackColor = Color.White;
            topbar.Controls.Add(lblClock);
            topbar.Controls.Add(lblUser);
            topbar.Controls.Add(lblTitle);
            topbar.Dock = DockStyle.Top;
            topbar.Location = new Point(250, 0);
            topbar.Name = "topbar";
            topbar.Size = new Size(1150, 58);
            topbar.TabIndex = 1;
            // 
            // lblClock
            // 
            lblClock.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblClock.Font = new Font("Segoe UI", 9.5F);
            lblClock.ForeColor = Color.FromArgb(100, 116, 139);
            lblClock.Location = new Point(930, 19);
            lblClock.Name = "lblClock";
            lblClock.Size = new Size(110, 20);
            lblClock.TabIndex = 2;
            lblClock.Text = "00:00:00";
            lblClock.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblUser
            // 
            lblUser.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblUser.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblUser.ForeColor = Color.FromArgb(15, 23, 42);
            lblUser.Location = new Point(640, 19);
            lblUser.Name = "lblUser";
            lblUser.Size = new Size(280, 20);
            lblUser.TabIndex = 1;
            lblUser.Text = "Admin • ADMIN";
            lblUser.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(15, 23, 42);
            lblTitle.Location = new Point(24, 16);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(197, 30);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Quản trị hệ thống";
            // 
            // contentHost
            // 
            contentHost.BackColor = Color.FromArgb(241, 245, 249);
            contentHost.Dock = DockStyle.Fill;
            contentHost.Location = new Point(250, 58);
            contentHost.Name = "contentHost";
            contentHost.Padding = new Padding(24);
            contentHost.Size = new Size(1150, 736);
            contentHost.TabIndex = 0;
            // 
            // statusStrip
            // 
            statusStrip.BackColor = Color.White;
            statusStrip.ImageScalingSize = new Size(20, 20);
            statusStrip.Items.AddRange(new ToolStripItem[] { lblStatusRight });
            statusStrip.Location = new Point(250, 794);
            statusStrip.Name = "statusStrip";
            statusStrip.Size = new Size(1150, 26);
            statusStrip.SizingGrip = false;
            statusStrip.TabIndex = 3;
            // 
            // lblStatusRight
            // 
            lblStatusRight.ForeColor = Color.FromArgb(100, 116, 139);
            lblStatusRight.Name = "lblStatusRight";
            lblStatusRight.Size = new Size(1013, 20);
            lblStatusRight.Spring = true;
            lblStatusRight.Text = "Phiên bản 1.0";
            lblStatusRight.TextAlign = ContentAlignment.MiddleRight;
            // 
            // clockTimer
            // 
            clockTimer.Interval = 1000;
            // 
            // AdminForm
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(241, 245, 249);
            ClientSize = new Size(1400, 820);
            Controls.Add(contentHost);
            Controls.Add(statusStrip);
            Controls.Add(topbar);
            Controls.Add(sidebar);
            Font = new Font("Segoe UI", 9.5F);
            KeyPreview = true;
            MinimumSize = new Size(1280, 760);
            Name = "AdminForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "STORYLINE · Quản trị hệ thống";
            WindowState = FormWindowState.Maximized;
            menuPanel.ResumeLayout(false);
            sidebar.ResumeLayout(false);
            bottomBox.ResumeLayout(false);
            brand.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picBrand).EndInit();
            topbar.ResumeLayout(false);
            topbar.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
