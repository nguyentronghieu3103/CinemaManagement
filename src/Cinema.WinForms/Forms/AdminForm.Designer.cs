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
        private System.Windows.Forms.Label lblBottomStatus;
        private System.Windows.Forms.Panel topbar;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.Label lblClock;
        private System.Windows.Forms.LinkLabel lnkLogout;
        private System.Windows.Forms.Panel contentHost;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusLeft;
        private System.Windows.Forms.ToolStripStatusLabel lblStatusRight;
        private System.Windows.Forms.Timer clockTimer;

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
            this.components = new System.ComponentModel.Container();
            this.sidebar = new System.Windows.Forms.Panel();
            this.brand = new System.Windows.Forms.Panel();
            this.picBrand = new System.Windows.Forms.PictureBox();
            this.lblBrand = new System.Windows.Forms.Label();
            this.menuPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.bottomBox = new System.Windows.Forms.Panel();
            this.lblBottomTitle = new System.Windows.Forms.Label();
            this.lblBottomStatus = new System.Windows.Forms.Label();
            this.topbar = new System.Windows.Forms.Panel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblUser = new System.Windows.Forms.Label();
            this.lblClock = new System.Windows.Forms.Label();
            this.lnkLogout = new System.Windows.Forms.LinkLabel();
            this.contentHost = new System.Windows.Forms.Panel();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblStatusLeft = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblStatusRight = new System.Windows.Forms.ToolStripStatusLabel();
            this.clockTimer = new System.Windows.Forms.Timer(this.components);
            this.sidebar.SuspendLayout();
            this.brand.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)this.picBrand).BeginInit();
            this.bottomBox.SuspendLayout();
            this.topbar.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            //
            // sidebar
            //
            this.sidebar.BackColor = UiTheme.SidebarBg;
            this.sidebar.Controls.Add(this.menuPanel);
            this.sidebar.Controls.Add(this.bottomBox);
            this.sidebar.Controls.Add(this.brand);
            this.sidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.sidebar.Location = new System.Drawing.Point(0, 0);
            this.sidebar.Name = "sidebar";
            this.sidebar.Size = new System.Drawing.Size(250, 820);
            this.sidebar.TabIndex = 2;
            //
            // brand
            //
            this.brand.BackColor = UiTheme.SidebarBg;
            this.brand.Controls.Add(this.lblBrand);
            this.brand.Controls.Add(this.picBrand);
            this.brand.Dock = System.Windows.Forms.DockStyle.Top;
            this.brand.Location = new System.Drawing.Point(0, 0);
            this.brand.Name = "brand";
            this.brand.Size = new System.Drawing.Size(250, 70);
            this.brand.TabIndex = 0;
            //
            // picBrand
            //
            this.picBrand.AccessibleName = "Logo STORYLINE";
            this.picBrand.Location = new System.Drawing.Point(14, 12);
            this.picBrand.Name = "picBrand";
            this.picBrand.Size = new System.Drawing.Size(46, 46);
            this.picBrand.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picBrand.TabIndex = 0;
            this.picBrand.TabStop = false;
            //
            // lblBrand
            //
            this.lblBrand.Font = new System.Drawing.Font("Segoe UI", 12.5F, System.Drawing.FontStyle.Bold);
            this.lblBrand.ForeColor = UiTheme.MainBg;
            this.lblBrand.Location = new System.Drawing.Point(62, 12);
            this.lblBrand.Name = "lblBrand";
            this.lblBrand.Size = new System.Drawing.Size(176, 46);
            this.lblBrand.TabIndex = 1;
            this.lblBrand.Text = "STORYLINE";
            this.lblBrand.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // menuPanel
            //
            this.menuPanel.AutoScroll = true;
            this.menuPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.menuPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.menuPanel.Location = new System.Drawing.Point(0, 70);
            this.menuPanel.Name = "menuPanel";
            this.menuPanel.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this.menuPanel.Size = new System.Drawing.Size(250, 676);
            this.menuPanel.TabIndex = 1;
            this.menuPanel.WrapContents = false;
            //
            // bottomBox
            //
            this.bottomBox.BackColor = UiTheme.SidebarBg;
            this.bottomBox.Controls.Add(this.lblBottomStatus);
            this.bottomBox.Controls.Add(this.lblBottomTitle);
            this.bottomBox.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.bottomBox.Location = new System.Drawing.Point(0, 746);
            this.bottomBox.Name = "bottomBox";
            this.bottomBox.Padding = new System.Windows.Forms.Padding(14, 10, 14, 10);
            this.bottomBox.Size = new System.Drawing.Size(250, 74);
            this.bottomBox.TabIndex = 2;
            //
            // lblBottomTitle
            //
            this.lblBottomTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblBottomTitle.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblBottomTitle.ForeColor = UiTheme.CardBg;
            this.lblBottomTitle.Location = new System.Drawing.Point(14, 10);
            this.lblBottomTitle.Name = "lblBottomTitle";
            this.lblBottomTitle.Size = new System.Drawing.Size(222, 24);
            this.lblBottomTitle.TabIndex = 0;
            this.lblBottomTitle.Text = "Quản trị hệ thống";
            //
            // lblBottomStatus
            //
            this.lblBottomStatus.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblBottomStatus.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblBottomStatus.ForeColor = UiTheme.Success;
            this.lblBottomStatus.Location = new System.Drawing.Point(14, 34);
            this.lblBottomStatus.Name = "lblBottomStatus";
            this.lblBottomStatus.Size = new System.Drawing.Size(222, 20);
            this.lblBottomStatus.TabIndex = 1;
            this.lblBottomStatus.Text = "● Đã đăng nhập (Admin)";
            //
            // topbar
            //
            this.topbar.BackColor = UiTheme.CardBg;
            this.topbar.Controls.Add(this.lnkLogout);
            this.topbar.Controls.Add(this.lblClock);
            this.topbar.Controls.Add(this.lblUser);
            this.topbar.Controls.Add(this.lblTitle);
            this.topbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.topbar.Location = new System.Drawing.Point(250, 0);
            this.topbar.Name = "topbar";
            this.topbar.Size = new System.Drawing.Size(1150, 58);
            this.topbar.TabIndex = 1;
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = UiTheme.TextMain;
            this.lblTitle.Location = new System.Drawing.Point(24, 16);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Quản trị hệ thống";
            //
            // lblUser
            //
            this.lblUser.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.lblUser.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblUser.ForeColor = UiTheme.TextMain;
            this.lblUser.Location = new System.Drawing.Point(640, 19);
            this.lblUser.Name = "lblUser";
            this.lblUser.Size = new System.Drawing.Size(280, 20);
            this.lblUser.TabIndex = 1;
            this.lblUser.Text = "Admin • ADMIN";
            this.lblUser.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblClock
            //
            this.lblClock.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.lblClock.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblClock.ForeColor = UiTheme.TextMuted;
            this.lblClock.Location = new System.Drawing.Point(930, 19);
            this.lblClock.Name = "lblClock";
            this.lblClock.Size = new System.Drawing.Size(110, 20);
            this.lblClock.TabIndex = 2;
            this.lblClock.Text = "00:00:00";
            this.lblClock.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lnkLogout
            //
            this.lnkLogout.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.lnkLogout.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lnkLogout.LinkColor = UiTheme.TextMain;
            this.lnkLogout.Location = new System.Drawing.Point(1045, 19);
            this.lnkLogout.Name = "lnkLogout";
            this.lnkLogout.Size = new System.Drawing.Size(90, 20);
            this.lnkLogout.TabIndex = 3;
            this.lnkLogout.TabStop = true;
            this.lnkLogout.Text = "→ Đăng xuất";
            this.lnkLogout.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // contentHost
            //
            this.contentHost.BackColor = UiTheme.MainBg;
            this.contentHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contentHost.Location = new System.Drawing.Point(250, 58);
            this.contentHost.Name = "contentHost";
            this.contentHost.Padding = new System.Windows.Forms.Padding(24);
            this.contentHost.Size = new System.Drawing.Size(1150, 740);
            this.contentHost.TabIndex = 0;
            //
            // statusStrip
            //
            this.statusStrip.BackColor = UiTheme.CardBg;
            this.statusStrip.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblStatusLeft,
            this.lblStatusRight});
            this.statusStrip.Location = new System.Drawing.Point(250, 798);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.RenderMode = System.Windows.Forms.ToolStripRenderMode.System;
            this.statusStrip.Size = new System.Drawing.Size(1150, 22);
            this.statusStrip.SizingGrip = false;
            this.statusStrip.TabIndex = 3;
            //
            // lblStatusLeft
            //
            this.lblStatusLeft.ForeColor = UiTheme.TextMuted;
            this.lblStatusLeft.Name = "lblStatusLeft";
            this.lblStatusLeft.Text = "Tài khoản: Admin";
            //
            // lblStatusRight
            //
            this.lblStatusRight.ForeColor = UiTheme.TextMuted;
            this.lblStatusRight.Name = "lblStatusRight";
            this.lblStatusRight.Spring = true;
            this.lblStatusRight.Text = "Phiên bản 1.0";
            this.lblStatusRight.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // clockTimer
            //
            this.clockTimer.Interval = 1000;
            //
            // AdminForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = UiTheme.MainBg;
            this.ClientSize = new System.Drawing.Size(1400, 820);
            this.Controls.Add(this.contentHost);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.topbar);
            this.Controls.Add(this.sidebar);
            // WinForms docking: higher index docks first, index 0 docks last (Fill).
            this.Controls.SetChildIndex(this.sidebar, 3);
            this.Controls.SetChildIndex(this.topbar, 2);
            this.Controls.SetChildIndex(this.statusStrip, 1);
            this.Controls.SetChildIndex(this.contentHost, 0);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.KeyPreview = true;
            this.MinimumSize = new System.Drawing.Size(1280, 760);
            this.Name = "AdminForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "STORYLINE · Quản trị hệ thống";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.sidebar.ResumeLayout(false);
            this.brand.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)this.picBrand).EndInit();
            this.bottomBox.ResumeLayout(false);
            this.topbar.ResumeLayout(false);
            this.topbar.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
