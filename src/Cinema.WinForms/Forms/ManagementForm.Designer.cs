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
        private System.Windows.Forms.Panel menuPanel;
        private System.Windows.Forms.Button btnMenu1;
        private System.Windows.Forms.Button btnMenu2;
        private System.Windows.Forms.Button btnMenu3;
        private System.Windows.Forms.Button btnMenu4;
        private System.Windows.Forms.Button btnMenu5;
        private System.Windows.Forms.Button btnMenu6;
        private System.Windows.Forms.Panel bottomBox;
        private System.Windows.Forms.Label lblBottomTitle;
        private System.Windows.Forms.Label lblBottomStatus;
        private System.Windows.Forms.Panel topbar;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblBell;
        private System.Windows.Forms.Label lblBadge;
        // btnEmergency removed - integrated into bell click (issue 2)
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
            menuPanel = new Panel();
            btnMenu6 = new Button();
            btnMenu5 = new Button();
            btnMenu4 = new Button();
            btnMenu3 = new Button();
            btnMenu2 = new Button();
            btnMenu1 = new Button();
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
            menuPanel.Controls.Add(btnMenu6);
            menuPanel.Controls.Add(btnMenu5);
            menuPanel.Controls.Add(btnMenu4);
            menuPanel.Controls.Add(btnMenu3);
            menuPanel.Controls.Add(btnMenu2);
            menuPanel.Controls.Add(btnMenu1);
            menuPanel.Dock = DockStyle.Fill;
            menuPanel.Location = new Point(0, 70);
            menuPanel.Name = "menuPanel";
            menuPanel.Padding = new Padding(0, 8, 0, 0);
            menuPanel.Size = new Size(250, 676);
            menuPanel.TabIndex = 1;
            // 
            // btnMenu6
            // 
            btnMenu6.BackColor = Color.FromArgb(30, 41, 59);
            btnMenu6.Cursor = Cursors.Hand;
            btnMenu6.FlatAppearance.BorderSize = 0;
            btnMenu6.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMenu6.FlatStyle = FlatStyle.Flat;
            btnMenu6.Font = new Font("Segoe UI", 10F);
            btnMenu6.ForeColor = Color.FromArgb(203, 213, 225);
            btnMenu6.Location = new Point(0, 248);
            btnMenu6.Name = "btnMenu6";
            btnMenu6.Padding = new Padding(18, 0, 0, 0);
            btnMenu6.Size = new Size(250, 46);
            btnMenu6.TabIndex = 5;
            btnMenu6.Text = "  6. Thành viên && Khách";
            btnMenu6.TextAlign = ContentAlignment.MiddleLeft;
            btnMenu6.UseVisualStyleBackColor = false;
            // 
            // btnMenu5
            // 
            btnMenu5.BackColor = Color.FromArgb(30, 41, 59);
            btnMenu5.Cursor = Cursors.Hand;
            btnMenu5.FlatAppearance.BorderSize = 0;
            btnMenu5.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMenu5.FlatStyle = FlatStyle.Flat;
            btnMenu5.Font = new Font("Segoe UI", 10F);
            btnMenu5.ForeColor = Color.FromArgb(203, 213, 225);
            btnMenu5.Location = new Point(0, 200);
            btnMenu5.Name = "btnMenu5";
            btnMenu5.Padding = new Padding(18, 0, 0, 0);
            btnMenu5.Size = new Size(250, 46);
            btnMenu5.TabIndex = 4;
            btnMenu5.Text = "  5. Đối soát ca làm";
            btnMenu5.TextAlign = ContentAlignment.MiddleLeft;
            btnMenu5.UseVisualStyleBackColor = false;
            // 
            // btnMenu4
            // 
            btnMenu4.BackColor = Color.FromArgb(30, 41, 59);
            btnMenu4.Cursor = Cursors.Hand;
            btnMenu4.FlatAppearance.BorderSize = 0;
            btnMenu4.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMenu4.FlatStyle = FlatStyle.Flat;
            btnMenu4.Font = new Font("Segoe UI", 10F);
            btnMenu4.ForeColor = Color.FromArgb(203, 213, 225);
            btnMenu4.Location = new Point(0, 152);
            btnMenu4.Name = "btnMenu4";
            btnMenu4.Padding = new Padding(18, 0, 0, 0);
            btnMenu4.Size = new Size(250, 46);
            btnMenu4.TabIndex = 3;
            btnMenu4.Text = "  4. Bắp nước && Kho (F&&B)";
            btnMenu4.TextAlign = ContentAlignment.MiddleLeft;
            btnMenu4.UseVisualStyleBackColor = false;
            // 
            // btnMenu3
            // 
            btnMenu3.BackColor = Color.FromArgb(30, 41, 59);
            btnMenu3.Cursor = Cursors.Hand;
            btnMenu3.FlatAppearance.BorderSize = 0;
            btnMenu3.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMenu3.FlatStyle = FlatStyle.Flat;
            btnMenu3.Font = new Font("Segoe UI", 10F);
            btnMenu3.ForeColor = Color.FromArgb(203, 213, 225);
            btnMenu3.Location = new Point(0, 104);
            btnMenu3.Name = "btnMenu3";
            btnMenu3.Padding = new Padding(18, 0, 0, 0);
            btnMenu3.Size = new Size(250, 46);
            btnMenu3.TabIndex = 2;
            btnMenu3.Text = "  3. Lịch chiếu && Giá vé";
            btnMenu3.TextAlign = ContentAlignment.MiddleLeft;
            btnMenu3.UseVisualStyleBackColor = false;
            btnMenu3.Click += btnMenu3_Click;
            // 
            // btnMenu2
            // 
            btnMenu2.BackColor = Color.FromArgb(30, 41, 59);
            btnMenu2.Cursor = Cursors.Hand;
            btnMenu2.FlatAppearance.BorderSize = 0;
            btnMenu2.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMenu2.FlatStyle = FlatStyle.Flat;
            btnMenu2.Font = new Font("Segoe UI", 10F);
            btnMenu2.ForeColor = Color.FromArgb(203, 213, 225);
            btnMenu2.Location = new Point(0, 56);
            btnMenu2.Name = "btnMenu2";
            btnMenu2.Padding = new Padding(18, 0, 0, 0);
            btnMenu2.Size = new Size(250, 46);
            btnMenu2.TabIndex = 1;
            btnMenu2.Text = "  2. Phim && Phòng chiếu";
            btnMenu2.TextAlign = ContentAlignment.MiddleLeft;
            btnMenu2.UseVisualStyleBackColor = false;
            // 
            // btnMenu1
            // 
            btnMenu1.BackColor = Color.FromArgb(30, 41, 59);
            btnMenu1.Cursor = Cursors.Hand;
            btnMenu1.FlatAppearance.BorderSize = 0;
            btnMenu1.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMenu1.FlatStyle = FlatStyle.Flat;
            btnMenu1.Font = new Font("Segoe UI", 10F);
            btnMenu1.ForeColor = Color.FromArgb(203, 213, 225);
            btnMenu1.Location = new Point(0, 8);
            btnMenu1.Name = "btnMenu1";
            btnMenu1.Padding = new Padding(18, 0, 0, 0);
            btnMenu1.Size = new Size(250, 46);
            btnMenu1.TabIndex = 0;
            btnMenu1.Text = "  1. Báo cáo && Dashboard";
            btnMenu1.TextAlign = ContentAlignment.MiddleLeft;
            btnMenu1.UseVisualStyleBackColor = false;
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
