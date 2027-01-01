using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Forms
{
    partial class ManagementForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel sidebar;
        private System.Windows.Forms.Panel brand;
        private System.Windows.Forms.PictureBox picBrand;
        private System.Windows.Forms.Label lblBrand;
        private System.Windows.Forms.FlowLayoutPanel menuPanel;
        private System.Windows.Forms.Button btnDashboard;
        private System.Windows.Forms.Label lblGroupCatalog;
        private System.Windows.Forms.Button btnMovies;
        private System.Windows.Forms.Button btnAuditoriums;
        private System.Windows.Forms.Button btnShowtimes;
        private System.Windows.Forms.Label lblGroupOperations;
        private System.Windows.Forms.Button btnConcessions;
        private System.Windows.Forms.Button btnShifts;
        private System.Windows.Forms.Button btnMembers;
        private System.Windows.Forms.Button btnVnpay;
        private System.Windows.Forms.Label lblGroupSystem;
        private System.Windows.Forms.Button btnAccounts;
        private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.Button btnLogs;
        private System.Windows.Forms.Panel bottomBox;
        private System.Windows.Forms.Label lblBottomTitle;
        private System.Windows.Forms.Label lblBottomStatus;
        private System.Windows.Forms.Panel topbar;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblBell;
        private System.Windows.Forms.Label lblBadge;
        private System.Windows.Forms.Panel contentHost;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusLeft;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusTime;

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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ManagementForm));
            sidebar = new Panel();
            menuPanel = new FlowLayoutPanel();
            btnDashboard = new Button();
            lblGroupCatalog = new Label();
            btnMovies = new Button();
            btnAuditoriums = new Button();
            btnShowtimes = new Button();
            lblGroupOperations = new Label();
            btnConcessions = new Button();
            btnShifts = new Button();
            btnMembers = new Button();
            btnVnpay = new Button();
            lblGroupSystem = new Label();
            btnAccounts = new Button();
            btnSettings = new Button();
            btnLogs = new Button();
            bottomBox = new Panel();
            lblBottomStatus = new Label();
            lblBottomTitle = new Label();
            brand = new Panel();
            lblBrand = new Label();
            picBrand = new PictureBox();
            topbar = new Panel();
            lblBadge = new Label();
            lblBell = new Label();
            lblTitle = new Label();
            contentHost = new Panel();
            statusStrip = new StatusStrip();
            lblStatusLeft = new ToolStripStatusLabel();
            lblStatusTime = new ToolStripStatusLabel();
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
            menuPanel.BackColor = Color.FromArgb(30, 41, 59);
            menuPanel.Controls.Add(btnDashboard);
            menuPanel.Controls.Add(lblGroupCatalog);
            menuPanel.Controls.Add(btnMovies);
            menuPanel.Controls.Add(btnAuditoriums);
            menuPanel.Controls.Add(btnShowtimes);
            menuPanel.Controls.Add(lblGroupOperations);
            menuPanel.Controls.Add(btnConcessions);
            menuPanel.Controls.Add(btnShifts);
            menuPanel.Controls.Add(btnMembers);
            menuPanel.Controls.Add(btnVnpay);
            menuPanel.Controls.Add(lblGroupSystem);
            menuPanel.Controls.Add(btnAccounts);
            menuPanel.Controls.Add(btnSettings);
            menuPanel.Controls.Add(btnLogs);
            menuPanel.Dock = DockStyle.Fill;
            menuPanel.FlowDirection = FlowDirection.TopDown;
            menuPanel.Location = new Point(0, 70);
            menuPanel.Name = "menuPanel";
            menuPanel.Padding = new Padding(0, 8, 0, 0);
            menuPanel.Size = new Size(250, 676);
            menuPanel.TabIndex = 1;
            menuPanel.WrapContents = false;
            // 
            // btnDashboard
            // 
            btnDashboard.BackColor = Color.FromArgb(30, 41, 59);
            btnDashboard.Cursor = Cursors.Hand;
            btnDashboard.FlatAppearance.BorderSize = 0;
            btnDashboard.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnDashboard.FlatStyle = FlatStyle.Flat;
            btnDashboard.Font = new Font("Segoe UI", 10F);
            btnDashboard.ForeColor = Color.FromArgb(203, 213, 225);
            btnDashboard.Location = new Point(0, 8);
            btnDashboard.Margin = new Padding(0, 0, 0, 2);
            btnDashboard.Name = "btnDashboard";
            btnDashboard.Padding = new Padding(18, 0, 0, 0);
            btnDashboard.Size = new Size(250, 44);
            btnDashboard.TabIndex = 0;
            btnDashboard.Text = "  Dashboard && báo cáo";
            btnDashboard.TextAlign = ContentAlignment.MiddleLeft;
            btnDashboard.UseVisualStyleBackColor = false;
            // 
            // lblGroupCatalog
            // 
            lblGroupCatalog.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupCatalog.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupCatalog.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupCatalog.Location = new Point(0, 54);
            lblGroupCatalog.Margin = new Padding(0);
            lblGroupCatalog.Name = "lblGroupCatalog";
            lblGroupCatalog.Padding = new Padding(18, 10, 0, 0);
            lblGroupCatalog.Size = new Size(250, 30);
            lblGroupCatalog.TabIndex = 1;
            lblGroupCatalog.Text = "PHIM && PHÒNG";
            // 
            // btnMovies
            // 
            btnMovies.BackColor = Color.FromArgb(30, 41, 59);
            btnMovies.Cursor = Cursors.Hand;
            btnMovies.FlatAppearance.BorderSize = 0;
            btnMovies.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMovies.FlatStyle = FlatStyle.Flat;
            btnMovies.Font = new Font("Segoe UI", 10F);
            btnMovies.ForeColor = Color.FromArgb(203, 213, 225);
            btnMovies.Location = new Point(0, 84);
            btnMovies.Margin = new Padding(0, 0, 0, 2);
            btnMovies.Name = "btnMovies";
            btnMovies.Padding = new Padding(18, 0, 0, 0);
            btnMovies.Size = new Size(250, 44);
            btnMovies.TabIndex = 2;
            btnMovies.Text = "  Phim && nhà phát hành";
            btnMovies.TextAlign = ContentAlignment.MiddleLeft;
            btnMovies.UseVisualStyleBackColor = false;
            // 
            // btnAuditoriums
            // 
            btnAuditoriums.BackColor = Color.FromArgb(30, 41, 59);
            btnAuditoriums.Cursor = Cursors.Hand;
            btnAuditoriums.FlatAppearance.BorderSize = 0;
            btnAuditoriums.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnAuditoriums.FlatStyle = FlatStyle.Flat;
            btnAuditoriums.Font = new Font("Segoe UI", 10F);
            btnAuditoriums.ForeColor = Color.FromArgb(203, 213, 225);
            btnAuditoriums.Location = new Point(0, 130);
            btnAuditoriums.Margin = new Padding(0, 0, 0, 2);
            btnAuditoriums.Name = "btnAuditoriums";
            btnAuditoriums.Padding = new Padding(18, 0, 0, 0);
            btnAuditoriums.Size = new Size(250, 44);
            btnAuditoriums.TabIndex = 3;
            btnAuditoriums.Text = "  Phòng chiếu";
            btnAuditoriums.TextAlign = ContentAlignment.MiddleLeft;
            btnAuditoriums.UseVisualStyleBackColor = false;
            // 
            // btnShowtimes
            // 
            btnShowtimes.BackColor = Color.FromArgb(30, 41, 59);
            btnShowtimes.Cursor = Cursors.Hand;
            btnShowtimes.FlatAppearance.BorderSize = 0;
            btnShowtimes.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnShowtimes.FlatStyle = FlatStyle.Flat;
            btnShowtimes.Font = new Font("Segoe UI", 10F);
            btnShowtimes.ForeColor = Color.FromArgb(203, 213, 225);
            btnShowtimes.Location = new Point(0, 176);
            btnShowtimes.Margin = new Padding(0, 0, 0, 2);
            btnShowtimes.Name = "btnShowtimes";
            btnShowtimes.Padding = new Padding(18, 0, 0, 0);
            btnShowtimes.Size = new Size(250, 44);
            btnShowtimes.TabIndex = 4;
            btnShowtimes.Text = "  Lịch chiếu && giá vé";
            btnShowtimes.TextAlign = ContentAlignment.MiddleLeft;
            btnShowtimes.UseVisualStyleBackColor = false;
            // 
            // lblGroupOperations
            // 
            lblGroupOperations.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupOperations.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupOperations.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupOperations.Location = new Point(0, 222);
            lblGroupOperations.Margin = new Padding(0);
            lblGroupOperations.Name = "lblGroupOperations";
            lblGroupOperations.Padding = new Padding(18, 10, 0, 0);
            lblGroupOperations.Size = new Size(250, 30);
            lblGroupOperations.TabIndex = 5;
            lblGroupOperations.Text = "VẬN HÀNH";
            // 
            // btnConcessions
            // 
            btnConcessions.BackColor = Color.FromArgb(30, 41, 59);
            btnConcessions.Cursor = Cursors.Hand;
            btnConcessions.FlatAppearance.BorderSize = 0;
            btnConcessions.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnConcessions.FlatStyle = FlatStyle.Flat;
            btnConcessions.Font = new Font("Segoe UI", 10F);
            btnConcessions.ForeColor = Color.FromArgb(203, 213, 225);
            btnConcessions.Location = new Point(0, 252);
            btnConcessions.Margin = new Padding(0, 0, 0, 2);
            btnConcessions.Name = "btnConcessions";
            btnConcessions.Padding = new Padding(18, 0, 0, 0);
            btnConcessions.Size = new Size(250, 44);
            btnConcessions.TabIndex = 6;
            btnConcessions.Text = "  Bắp nước && kho";
            btnConcessions.TextAlign = ContentAlignment.MiddleLeft;
            btnConcessions.UseVisualStyleBackColor = false;
            // 
            // btnShifts
            // 
            btnShifts.BackColor = Color.FromArgb(30, 41, 59);
            btnShifts.Cursor = Cursors.Hand;
            btnShifts.FlatAppearance.BorderSize = 0;
            btnShifts.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnShifts.FlatStyle = FlatStyle.Flat;
            btnShifts.Font = new Font("Segoe UI", 10F);
            btnShifts.ForeColor = Color.FromArgb(203, 213, 225);
            btnShifts.Location = new Point(0, 298);
            btnShifts.Margin = new Padding(0, 0, 0, 2);
            btnShifts.Name = "btnShifts";
            btnShifts.Padding = new Padding(18, 0, 0, 0);
            btnShifts.Size = new Size(250, 44);
            btnShifts.TabIndex = 7;
            btnShifts.Text = "  Ca làm";
            btnShifts.TextAlign = ContentAlignment.MiddleLeft;
            btnShifts.UseVisualStyleBackColor = false;
            // 
            // btnMembers
            // 
            btnMembers.BackColor = Color.FromArgb(30, 41, 59);
            btnMembers.Cursor = Cursors.Hand;
            btnMembers.FlatAppearance.BorderSize = 0;
            btnMembers.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMembers.FlatStyle = FlatStyle.Flat;
            btnMembers.Font = new Font("Segoe UI", 10F);
            btnMembers.ForeColor = Color.FromArgb(203, 213, 225);
            btnMembers.Location = new Point(0, 344);
            btnMembers.Margin = new Padding(0, 0, 0, 2);
            btnMembers.Name = "btnMembers";
            btnMembers.Padding = new Padding(18, 0, 0, 0);
            btnMembers.Size = new Size(250, 44);
            btnMembers.TabIndex = 8;
            btnMembers.Text = "  Thành viên";
            btnMembers.TextAlign = ContentAlignment.MiddleLeft;
            btnMembers.UseVisualStyleBackColor = false;
            // 
            // btnVnpay
            // 
            btnVnpay.BackColor = Color.FromArgb(30, 41, 59);
            btnVnpay.Cursor = Cursors.Hand;
            btnVnpay.FlatAppearance.BorderSize = 0;
            btnVnpay.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnVnpay.FlatStyle = FlatStyle.Flat;
            btnVnpay.Font = new Font("Segoe UI", 10F);
            btnVnpay.ForeColor = Color.FromArgb(203, 213, 225);
            btnVnpay.Location = new Point(0, 390);
            btnVnpay.Margin = new Padding(0, 0, 0, 2);
            btnVnpay.Name = "btnVnpay";
            btnVnpay.Padding = new Padding(18, 0, 0, 0);
            btnVnpay.Size = new Size(250, 44);
            btnVnpay.TabIndex = 9;
            btnVnpay.Text = "  Đối soát VNPAY";
            btnVnpay.TextAlign = ContentAlignment.MiddleLeft;
            btnVnpay.UseVisualStyleBackColor = false;
            // 
            // lblGroupSystem
            // 
            lblGroupSystem.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupSystem.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupSystem.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupSystem.Location = new Point(0, 436);
            lblGroupSystem.Margin = new Padding(0);
            lblGroupSystem.Name = "lblGroupSystem";
            lblGroupSystem.Padding = new Padding(18, 10, 0, 0);
            lblGroupSystem.Size = new Size(250, 30);
            lblGroupSystem.TabIndex = 10;
            lblGroupSystem.Text = "HỆ THỐNG";
            // 
            // btnAccounts
            // 
            btnAccounts.BackColor = Color.FromArgb(30, 41, 59);
            btnAccounts.Cursor = Cursors.Hand;
            btnAccounts.FlatAppearance.BorderSize = 0;
            btnAccounts.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnAccounts.FlatStyle = FlatStyle.Flat;
            btnAccounts.Font = new Font("Segoe UI", 10F);
            btnAccounts.ForeColor = Color.FromArgb(203, 213, 225);
            btnAccounts.Location = new Point(0, 466);
            btnAccounts.Margin = new Padding(0, 0, 0, 2);
            btnAccounts.Name = "btnAccounts";
            btnAccounts.Padding = new Padding(18, 0, 0, 0);
            btnAccounts.Size = new Size(250, 44);
            btnAccounts.TabIndex = 11;
            btnAccounts.Text = "  Tài khoản && phân quyền";
            btnAccounts.TextAlign = ContentAlignment.MiddleLeft;
            btnAccounts.UseVisualStyleBackColor = false;
            // 
            // btnSettings
            // 
            btnSettings.BackColor = Color.FromArgb(30, 41, 59);
            btnSettings.Cursor = Cursors.Hand;
            btnSettings.FlatAppearance.BorderSize = 0;
            btnSettings.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnSettings.FlatStyle = FlatStyle.Flat;
            btnSettings.Font = new Font("Segoe UI", 10F);
            btnSettings.ForeColor = Color.FromArgb(203, 213, 225);
            btnSettings.Location = new Point(0, 512);
            btnSettings.Margin = new Padding(0, 0, 0, 2);
            btnSettings.Name = "btnSettings";
            btnSettings.Padding = new Padding(18, 0, 0, 0);
            btnSettings.Size = new Size(250, 44);
            btnSettings.TabIndex = 12;
            btnSettings.Text = "  Cấu hình rạp";
            btnSettings.TextAlign = ContentAlignment.MiddleLeft;
            btnSettings.UseVisualStyleBackColor = false;
            // 
            // btnLogs
            // 
            btnLogs.BackColor = Color.FromArgb(30, 41, 59);
            btnLogs.Cursor = Cursors.Hand;
            btnLogs.FlatAppearance.BorderSize = 0;
            btnLogs.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnLogs.FlatStyle = FlatStyle.Flat;
            btnLogs.Font = new Font("Segoe UI", 10F);
            btnLogs.ForeColor = Color.FromArgb(203, 213, 225);
            btnLogs.Location = new Point(0, 558);
            btnLogs.Margin = new Padding(0, 0, 0, 2);
            btnLogs.Name = "btnLogs";
            btnLogs.Padding = new Padding(18, 0, 0, 0);
            btnLogs.Size = new Size(250, 44);
            btnLogs.TabIndex = 13;
            btnLogs.Text = "  Nhật ký";
            btnLogs.TextAlign = ContentAlignment.MiddleLeft;
            btnLogs.UseVisualStyleBackColor = false;
            // 
            // bottomBox
            // 
            bottomBox.BackColor = Color.FromArgb(30, 41, 59);
            bottomBox.Controls.Add(lblBottomStatus);
            bottomBox.Controls.Add(lblBottomTitle);
            bottomBox.Dock = DockStyle.Bottom;
            bottomBox.Location = new Point(0, 746);
            bottomBox.Name = "bottomBox";
            bottomBox.Padding = new Padding(14, 10, 14, 10);
            bottomBox.Size = new Size(250, 74);
            bottomBox.TabIndex = 2;
            // 
            // lblBottomStatus
            // 
            lblBottomStatus.Dock = DockStyle.Top;
            lblBottomStatus.Font = new Font("Segoe UI", 8.5F);
            lblBottomStatus.ForeColor = Color.FromArgb(22, 163, 74);
            lblBottomStatus.Location = new Point(14, 34);
            lblBottomStatus.Name = "lblBottomStatus";
            lblBottomStatus.Size = new Size(222, 20);
            lblBottomStatus.TabIndex = 1;
            lblBottomStatus.Text = "● Đang trực ca";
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
            lblBottomTitle.Text = "Quản Lý Rạp";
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
            picBrand.Image = (Image)resources.GetObject("picBrand.Image");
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
            topbar.Controls.Add(lblBadge);
            topbar.Controls.Add(lblBell);
            topbar.Controls.Add(lblTitle);
            topbar.Dock = DockStyle.Top;
            topbar.Location = new Point(250, 0);
            topbar.Name = "topbar";
            topbar.Size = new Size(1150, 58);
            topbar.TabIndex = 1;
            // 
            // lblBadge
            // 
            lblBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblBadge.BackColor = Color.FromArgb(220, 38, 38);
            lblBadge.Cursor = Cursors.Hand;
            lblBadge.Font = new Font("Segoe UI", 7F, FontStyle.Bold);
            lblBadge.ForeColor = Color.White;
            lblBadge.Location = new Point(1102, 8);
            lblBadge.Name = "lblBadge";
            lblBadge.Size = new Size(20, 20);
            lblBadge.TabIndex = 2;
            lblBadge.Text = "3";
            lblBadge.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblBell
            // 
            lblBell.AccessibleName = "Yêu cầu chờ duyệt";
            lblBell.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblBell.AutoSize = true;
            lblBell.Cursor = Cursors.Hand;
            lblBell.Font = new Font("Segoe MDL2 Assets", 14F);
            lblBell.ForeColor = Color.FromArgb(15, 23, 42);
            lblBell.Location = new Point(1080, 14);
            lblBell.Name = "lblBell";
            lblBell.Size = new Size(34, 24);
            lblBell.TabIndex = 1;
            lblBell.Text = "";
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(15, 23, 42);
            lblTitle.Location = new Point(24, 16);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(439, 30);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Hệ thống Quản lý Rạp Chiếu Phim Nội bộ";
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
            statusStrip.Items.AddRange(new ToolStripItem[] { lblStatusLeft, lblStatusTime });
            statusStrip.Location = new Point(250, 794);
            statusStrip.Name = "statusStrip";
            statusStrip.Size = new Size(1150, 26);
            statusStrip.SizingGrip = false;
            statusStrip.TabIndex = 3;
            // 
            // lblStatusLeft
            // 
            lblStatusLeft.ForeColor = Color.FromArgb(100, 116, 139);
            lblStatusLeft.Name = "lblStatusLeft";
            lblStatusLeft.Size = new Size(438, 20);
            lblStatusLeft.Text = "Trạng thái: Sẵn sàng (UI Preview Mode)  |  Tài khoản: Quản Lý Rạp";
            // 
            // lblStatusTime
            // 
            lblStatusTime.ForeColor = Color.FromArgb(100, 116, 139);
            lblStatusTime.Name = "lblStatusTime";
            lblStatusTime.Size = new Size(697, 20);
            lblStatusTime.Spring = true;
            lblStatusTime.TextAlign = ContentAlignment.MiddleRight;
            // 
            // ManagementForm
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
            MinimumSize = new Size(1400, 820);
            Name = "ManagementForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "STORYLINE · Quản lý rạp";
            WindowState = FormWindowState.Maximized;
            sidebar.ResumeLayout(false);
            menuPanel.ResumeLayout(false);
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
