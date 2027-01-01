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
        private System.Windows.Forms.Label lblGroupAccount;
        private System.Windows.Forms.Button btnAccounts;
        private System.Windows.Forms.Button btnRoles;
        private System.Windows.Forms.Label lblGroupCatalog;
        private System.Windows.Forms.Button btnMovies;
        private System.Windows.Forms.Button btnDistributors;
        private System.Windows.Forms.Button btnAuditoriums;
        private System.Windows.Forms.Label lblGroupConfig;
        private System.Windows.Forms.Button btnCinemaSettings;
        private System.Windows.Forms.Button btnPolicy;
        private System.Windows.Forms.Button btnIntegrations;
        private System.Windows.Forms.Label lblGroupMonitor;
        private System.Windows.Forms.Button btnErrorLog;
        private System.Windows.Forms.Button btnAuditLog;
        private System.Windows.Forms.Button btnShiftApproval;
        private System.Windows.Forms.Button btnVnpay;
        private System.Windows.Forms.Button btnVnpayLegacy;
        private System.Windows.Forms.Button btnRefunds;
        private System.Windows.Forms.Label lblGroupDatabase;
        private System.Windows.Forms.Button btnBackup;
        private System.Windows.Forms.Button btnMaintenance;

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
            lblGroupAccount = new Label();
            btnAccounts = new Button();
            btnRoles = new Button();
            lblGroupCatalog = new Label();
            btnMovies = new Button();
            btnDistributors = new Button();
            btnAuditoriums = new Button();
            lblGroupConfig = new Label();
            btnCinemaSettings = new Button();
            btnPolicy = new Button();
            btnIntegrations = new Button();
            lblGroupMonitor = new Label();
            btnErrorLog = new Button();
            btnAuditLog = new Button();
            btnShiftApproval = new Button();
            btnVnpay = new Button();
            btnVnpayLegacy = new Button();
            btnRefunds = new Button();
            lblGroupDatabase = new Label();
            btnBackup = new Button();
            btnMaintenance = new Button();
            bottomBox = new Panel();
            lblBottomStatus = new Label();
            lblBottomTitle = new Label();
            brand = new Panel();
            lblBrand = new Label();
            picBrand = new PictureBox();
            topbar = new Panel();
            lnkLogout = new LinkLabel();
            lblClock = new Label();
            lblUser = new Label();
            lblTitle = new Label();
            contentHost = new Panel();
            statusStrip = new StatusStrip();
            lblStatusLeft = new ToolStripStatusLabel();
            lblStatusRight = new ToolStripStatusLabel();
            clockTimer = new System.Windows.Forms.Timer(components);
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
            menuPanel.Controls.Add(btnRoles);
            menuPanel.Controls.Add(lblGroupCatalog);
            menuPanel.Controls.Add(btnMovies);
            menuPanel.Controls.Add(btnDistributors);
            menuPanel.Controls.Add(btnAuditoriums);
            menuPanel.Controls.Add(lblGroupConfig);
            menuPanel.Controls.Add(btnCinemaSettings);
            menuPanel.Controls.Add(btnPolicy);
            menuPanel.Controls.Add(btnIntegrations);
            menuPanel.Controls.Add(lblGroupMonitor);
            menuPanel.Controls.Add(btnErrorLog);
            menuPanel.Controls.Add(btnAuditLog);
            menuPanel.Controls.Add(btnShiftApproval);
            menuPanel.Controls.Add(btnVnpay);
            menuPanel.Controls.Add(btnVnpayLegacy);
            menuPanel.Controls.Add(btnRefunds);
            menuPanel.Controls.Add(lblGroupDatabase);
            menuPanel.Controls.Add(btnBackup);
            menuPanel.Controls.Add(btnMaintenance);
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
            lblGroupAccount.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupAccount.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupAccount.ForeColor = Color.FromArgb(100, 116, 139);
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
            btnAccounts.BackColor = Color.FromArgb(30, 41, 59);
            btnAccounts.Cursor = Cursors.Hand;
            btnAccounts.FlatAppearance.BorderSize = 0;
            btnAccounts.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnAccounts.FlatStyle = FlatStyle.Flat;
            btnAccounts.Font = new Font("Segoe UI", 10F);
            btnAccounts.ForeColor = Color.FromArgb(203, 213, 225);
            btnAccounts.Location = new Point(0, 34);
            btnAccounts.Margin = new Padding(0);
            btnAccounts.Name = "btnAccounts";
            btnAccounts.Padding = new Padding(18, 0, 0, 0);
            btnAccounts.Size = new Size(250, 40);
            btnAccounts.TabIndex = 1;
            btnAccounts.Text = "  Quản lý tài khoản";
            btnAccounts.TextAlign = ContentAlignment.MiddleLeft;
            btnAccounts.UseVisualStyleBackColor = false;
            // 
            // btnRoles
            // 
            btnRoles.BackColor = Color.FromArgb(30, 41, 59);
            btnRoles.Cursor = Cursors.Hand;
            btnRoles.FlatAppearance.BorderSize = 0;
            btnRoles.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnRoles.FlatStyle = FlatStyle.Flat;
            btnRoles.Font = new Font("Segoe UI", 10F);
            btnRoles.ForeColor = Color.FromArgb(203, 213, 225);
            btnRoles.Location = new Point(0, 74);
            btnRoles.Margin = new Padding(0);
            btnRoles.Name = "btnRoles";
            btnRoles.Padding = new Padding(18, 0, 0, 0);
            btnRoles.Size = new Size(250, 40);
            btnRoles.TabIndex = 2;
            btnRoles.Text = "  Phân quyền";
            btnRoles.TextAlign = ContentAlignment.MiddleLeft;
            btnRoles.UseVisualStyleBackColor = false;
            // 
            // lblGroupCatalog
            // 
            lblGroupCatalog.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupCatalog.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupCatalog.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupCatalog.Location = new Point(0, 114);
            lblGroupCatalog.Margin = new Padding(0);
            lblGroupCatalog.Name = "lblGroupCatalog";
            lblGroupCatalog.Padding = new Padding(18, 10, 0, 0);
            lblGroupCatalog.Size = new Size(250, 30);
            lblGroupCatalog.TabIndex = 3;
            lblGroupCatalog.Text = "DANH MỤC";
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
            btnMovies.Location = new Point(0, 144);
            btnMovies.Margin = new Padding(0);
            btnMovies.Name = "btnMovies";
            btnMovies.Padding = new Padding(18, 0, 0, 0);
            btnMovies.Size = new Size(250, 40);
            btnMovies.TabIndex = 4;
            btnMovies.Text = "  Danh mục phim";
            btnMovies.TextAlign = ContentAlignment.MiddleLeft;
            btnMovies.UseVisualStyleBackColor = false;
            // 
            // btnDistributors
            // 
            btnDistributors.BackColor = Color.FromArgb(30, 41, 59);
            btnDistributors.Cursor = Cursors.Hand;
            btnDistributors.FlatAppearance.BorderSize = 0;
            btnDistributors.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnDistributors.FlatStyle = FlatStyle.Flat;
            btnDistributors.Font = new Font("Segoe UI", 10F);
            btnDistributors.ForeColor = Color.FromArgb(203, 213, 225);
            btnDistributors.Location = new Point(0, 184);
            btnDistributors.Margin = new Padding(0);
            btnDistributors.Name = "btnDistributors";
            btnDistributors.Padding = new Padding(18, 0, 0, 0);
            btnDistributors.Size = new Size(250, 40);
            btnDistributors.TabIndex = 5;
            btnDistributors.Text = "  Nhà phát hành";
            btnDistributors.TextAlign = ContentAlignment.MiddleLeft;
            btnDistributors.UseVisualStyleBackColor = false;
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
            btnAuditoriums.Location = new Point(0, 224);
            btnAuditoriums.Margin = new Padding(0);
            btnAuditoriums.Name = "btnAuditoriums";
            btnAuditoriums.Padding = new Padding(18, 0, 0, 0);
            btnAuditoriums.Size = new Size(250, 40);
            btnAuditoriums.TabIndex = 6;
            btnAuditoriums.Text = "  Phòng chiếu";
            btnAuditoriums.TextAlign = ContentAlignment.MiddleLeft;
            btnAuditoriums.UseVisualStyleBackColor = false;
            // 
            // lblGroupConfig
            // 
            lblGroupConfig.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupConfig.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupConfig.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupConfig.Location = new Point(0, 264);
            lblGroupConfig.Margin = new Padding(0);
            lblGroupConfig.Name = "lblGroupConfig";
            lblGroupConfig.Padding = new Padding(18, 10, 0, 0);
            lblGroupConfig.Size = new Size(250, 30);
            lblGroupConfig.TabIndex = 7;
            lblGroupConfig.Text = "CẤU HÌNH";
            // 
            // btnCinemaSettings
            // 
            btnCinemaSettings.BackColor = Color.FromArgb(30, 41, 59);
            btnCinemaSettings.Cursor = Cursors.Hand;
            btnCinemaSettings.FlatAppearance.BorderSize = 0;
            btnCinemaSettings.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnCinemaSettings.FlatStyle = FlatStyle.Flat;
            btnCinemaSettings.Font = new Font("Segoe UI", 10F);
            btnCinemaSettings.ForeColor = Color.FromArgb(203, 213, 225);
            btnCinemaSettings.Location = new Point(0, 294);
            btnCinemaSettings.Margin = new Padding(0);
            btnCinemaSettings.Name = "btnCinemaSettings";
            btnCinemaSettings.Padding = new Padding(18, 0, 0, 0);
            btnCinemaSettings.Size = new Size(250, 40);
            btnCinemaSettings.TabIndex = 8;
            btnCinemaSettings.Text = "  Cấu hình rạp";
            btnCinemaSettings.TextAlign = ContentAlignment.MiddleLeft;
            btnCinemaSettings.UseVisualStyleBackColor = false;
            // 
            // btnPolicy
            // 
            btnPolicy.BackColor = Color.FromArgb(30, 41, 59);
            btnPolicy.Cursor = Cursors.Hand;
            btnPolicy.FlatAppearance.BorderSize = 0;
            btnPolicy.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnPolicy.FlatStyle = FlatStyle.Flat;
            btnPolicy.Font = new Font("Segoe UI", 10F);
            btnPolicy.ForeColor = Color.FromArgb(203, 213, 225);
            btnPolicy.Location = new Point(0, 334);
            btnPolicy.Margin = new Padding(0);
            btnPolicy.Name = "btnPolicy";
            btnPolicy.Padding = new Padding(18, 0, 0, 0);
            btnPolicy.Size = new Size(250, 40);
            btnPolicy.TabIndex = 9;
            btnPolicy.Text = "  Chính sách rạp";
            btnPolicy.TextAlign = ContentAlignment.MiddleLeft;
            btnPolicy.UseVisualStyleBackColor = false;
            // 
            // btnIntegrations
            // 
            btnIntegrations.BackColor = Color.FromArgb(30, 41, 59);
            btnIntegrations.Cursor = Cursors.Hand;
            btnIntegrations.FlatAppearance.BorderSize = 0;
            btnIntegrations.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnIntegrations.FlatStyle = FlatStyle.Flat;
            btnIntegrations.Font = new Font("Segoe UI", 10F);
            btnIntegrations.ForeColor = Color.FromArgb(203, 213, 225);
            btnIntegrations.Location = new Point(0, 374);
            btnIntegrations.Margin = new Padding(0);
            btnIntegrations.Name = "btnIntegrations";
            btnIntegrations.Padding = new Padding(18, 0, 0, 0);
            btnIntegrations.Size = new Size(250, 40);
            btnIntegrations.TabIndex = 10;
            btnIntegrations.Text = "  Hệ thống && API";
            btnIntegrations.TextAlign = ContentAlignment.MiddleLeft;
            btnIntegrations.UseVisualStyleBackColor = false;
            // 
            // lblGroupMonitor
            // 
            lblGroupMonitor.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupMonitor.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupMonitor.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupMonitor.Location = new Point(0, 414);
            lblGroupMonitor.Margin = new Padding(0);
            lblGroupMonitor.Name = "lblGroupMonitor";
            lblGroupMonitor.Padding = new Padding(18, 10, 0, 0);
            lblGroupMonitor.Size = new Size(250, 30);
            lblGroupMonitor.TabIndex = 11;
            lblGroupMonitor.Text = "GIÁM SÁT";
            // 
            // btnErrorLog
            // 
            btnErrorLog.BackColor = Color.FromArgb(30, 41, 59);
            btnErrorLog.Cursor = Cursors.Hand;
            btnErrorLog.FlatAppearance.BorderSize = 0;
            btnErrorLog.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnErrorLog.FlatStyle = FlatStyle.Flat;
            btnErrorLog.Font = new Font("Segoe UI", 10F);
            btnErrorLog.ForeColor = Color.FromArgb(203, 213, 225);
            btnErrorLog.Location = new Point(0, 444);
            btnErrorLog.Margin = new Padding(0);
            btnErrorLog.Name = "btnErrorLog";
            btnErrorLog.Padding = new Padding(18, 0, 0, 0);
            btnErrorLog.Size = new Size(250, 40);
            btnErrorLog.TabIndex = 12;
            btnErrorLog.Text = "  Nhật ký lỗi";
            btnErrorLog.TextAlign = ContentAlignment.MiddleLeft;
            btnErrorLog.UseVisualStyleBackColor = false;
            // 
            // btnAuditLog
            // 
            btnAuditLog.BackColor = Color.FromArgb(30, 41, 59);
            btnAuditLog.Cursor = Cursors.Hand;
            btnAuditLog.FlatAppearance.BorderSize = 0;
            btnAuditLog.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnAuditLog.FlatStyle = FlatStyle.Flat;
            btnAuditLog.Font = new Font("Segoe UI", 10F);
            btnAuditLog.ForeColor = Color.FromArgb(203, 213, 225);
            btnAuditLog.Location = new Point(0, 484);
            btnAuditLog.Margin = new Padding(0);
            btnAuditLog.Name = "btnAuditLog";
            btnAuditLog.Padding = new Padding(18, 0, 0, 0);
            btnAuditLog.Size = new Size(250, 40);
            btnAuditLog.TabIndex = 13;
            btnAuditLog.Text = "  Nhật ký hoạt động";
            btnAuditLog.TextAlign = ContentAlignment.MiddleLeft;
            btnAuditLog.UseVisualStyleBackColor = false;
            // 
            // btnShiftApproval
            // 
            btnShiftApproval.BackColor = Color.FromArgb(30, 41, 59);
            btnShiftApproval.Cursor = Cursors.Hand;
            btnShiftApproval.FlatAppearance.BorderSize = 0;
            btnShiftApproval.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnShiftApproval.FlatStyle = FlatStyle.Flat;
            btnShiftApproval.Font = new Font("Segoe UI", 10F);
            btnShiftApproval.ForeColor = Color.FromArgb(203, 213, 225);
            btnShiftApproval.Location = new Point(0, 524);
            btnShiftApproval.Margin = new Padding(0);
            btnShiftApproval.Name = "btnShiftApproval";
            btnShiftApproval.Padding = new Padding(18, 0, 0, 0);
            btnShiftApproval.Size = new Size(250, 40);
            btnShiftApproval.TabIndex = 14;
            btnShiftApproval.Text = "  Duyệt ca";
            btnShiftApproval.TextAlign = ContentAlignment.MiddleLeft;
            btnShiftApproval.UseVisualStyleBackColor = false;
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
            btnVnpay.Location = new Point(0, 564);
            btnVnpay.Margin = new Padding(0);
            btnVnpay.Name = "btnVnpay";
            btnVnpay.Padding = new Padding(18, 0, 0, 0);
            btnVnpay.Size = new Size(250, 40);
            btnVnpay.TabIndex = 15;
            btnVnpay.Text = "  Đối soát VNPAY";
            btnVnpay.TextAlign = ContentAlignment.MiddleLeft;
            btnVnpay.UseVisualStyleBackColor = false;
            // 
            // btnVnpayLegacy
            // 
            btnVnpayLegacy.BackColor = Color.FromArgb(30, 41, 59);
            btnVnpayLegacy.Cursor = Cursors.Hand;
            btnVnpayLegacy.FlatAppearance.BorderSize = 0;
            btnVnpayLegacy.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnVnpayLegacy.FlatStyle = FlatStyle.Flat;
            btnVnpayLegacy.Font = new Font("Segoe UI", 10F);
            btnVnpayLegacy.ForeColor = Color.FromArgb(203, 213, 225);
            btnVnpayLegacy.Location = new Point(0, 604);
            btnVnpayLegacy.Margin = new Padding(0);
            btnVnpayLegacy.Name = "btnVnpayLegacy";
            btnVnpayLegacy.Padding = new Padding(18, 0, 0, 0);
            btnVnpayLegacy.Size = new Size(250, 40);
            btnVnpayLegacy.TabIndex = 16;
            btnVnpayLegacy.Text = "  Đối soát đơn Web cũ";
            btnVnpayLegacy.TextAlign = ContentAlignment.MiddleLeft;
            btnVnpayLegacy.UseVisualStyleBackColor = false;
            // 
            // btnRefunds
            // 
            btnRefunds.BackColor = Color.FromArgb(30, 41, 59);
            btnRefunds.Cursor = Cursors.Hand;
            btnRefunds.FlatAppearance.BorderSize = 0;
            btnRefunds.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnRefunds.FlatStyle = FlatStyle.Flat;
            btnRefunds.Font = new Font("Segoe UI", 10F);
            btnRefunds.ForeColor = Color.FromArgb(203, 213, 225);
            btnRefunds.Location = new Point(0, 644);
            btnRefunds.Margin = new Padding(0);
            btnRefunds.Name = "btnRefunds";
            btnRefunds.Padding = new Padding(18, 0, 0, 0);
            btnRefunds.Size = new Size(250, 40);
            btnRefunds.TabIndex = 17;
            btnRefunds.Text = "  Duyệt hoàn tiền";
            btnRefunds.TextAlign = ContentAlignment.MiddleLeft;
            btnRefunds.UseVisualStyleBackColor = false;
            // 
            // lblGroupDatabase
            // 
            lblGroupDatabase.BackColor = Color.FromArgb(30, 41, 59);
            lblGroupDatabase.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblGroupDatabase.ForeColor = Color.FromArgb(100, 116, 139);
            lblGroupDatabase.Location = new Point(0, 684);
            lblGroupDatabase.Margin = new Padding(0);
            lblGroupDatabase.Name = "lblGroupDatabase";
            lblGroupDatabase.Padding = new Padding(18, 10, 0, 0);
            lblGroupDatabase.Size = new Size(250, 30);
            lblGroupDatabase.TabIndex = 18;
            lblGroupDatabase.Text = "CƠ SỞ DỮ LIỆU";
            // 
            // btnBackup
            // 
            btnBackup.BackColor = Color.FromArgb(30, 41, 59);
            btnBackup.Cursor = Cursors.Hand;
            btnBackup.FlatAppearance.BorderSize = 0;
            btnBackup.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnBackup.FlatStyle = FlatStyle.Flat;
            btnBackup.Font = new Font("Segoe UI", 10F);
            btnBackup.ForeColor = Color.FromArgb(203, 213, 225);
            btnBackup.Location = new Point(0, 714);
            btnBackup.Margin = new Padding(0);
            btnBackup.Name = "btnBackup";
            btnBackup.Padding = new Padding(18, 0, 0, 0);
            btnBackup.Size = new Size(250, 40);
            btnBackup.TabIndex = 19;
            btnBackup.Text = "  Sao lưu && phục hồi";
            btnBackup.TextAlign = ContentAlignment.MiddleLeft;
            btnBackup.UseVisualStyleBackColor = false;
            // 
            // btnMaintenance
            // 
            btnMaintenance.BackColor = Color.FromArgb(30, 41, 59);
            btnMaintenance.Cursor = Cursors.Hand;
            btnMaintenance.FlatAppearance.BorderSize = 0;
            btnMaintenance.FlatAppearance.MouseOverBackColor = Color.FromArgb(39, 53, 73);
            btnMaintenance.FlatStyle = FlatStyle.Flat;
            btnMaintenance.Font = new Font("Segoe UI", 10F);
            btnMaintenance.ForeColor = Color.FromArgb(203, 213, 225);
            btnMaintenance.Location = new Point(0, 754);
            btnMaintenance.Margin = new Padding(0);
            btnMaintenance.Name = "btnMaintenance";
            btnMaintenance.Padding = new Padding(18, 0, 0, 0);
            btnMaintenance.Size = new Size(250, 40);
            btnMaintenance.TabIndex = 20;
            btnMaintenance.Text = "  Bảo trì dữ liệu";
            btnMaintenance.TextAlign = ContentAlignment.MiddleLeft;
            btnMaintenance.UseVisualStyleBackColor = false;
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
            lblBottomStatus.Text = "● Đã đăng nhập (Admin)";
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
            topbar.Controls.Add(lnkLogout);
            topbar.Controls.Add(lblClock);
            topbar.Controls.Add(lblUser);
            topbar.Controls.Add(lblTitle);
            topbar.Dock = DockStyle.Top;
            topbar.Location = new Point(250, 0);
            topbar.Name = "topbar";
            topbar.Size = new Size(1150, 58);
            topbar.TabIndex = 1;
            // 
            // lnkLogout
            // 
            lnkLogout.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lnkLogout.Font = new Font("Segoe UI", 9.5F);
            lnkLogout.LinkColor = Color.FromArgb(15, 23, 42);
            lnkLogout.Location = new Point(1045, 19);
            lnkLogout.Name = "lnkLogout";
            lnkLogout.Size = new Size(90, 20);
            lnkLogout.TabIndex = 3;
            lnkLogout.TabStop = true;
            lnkLogout.Text = "→ Đăng xuất";
            lnkLogout.TextAlign = ContentAlignment.MiddleCenter;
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
            statusStrip.Items.AddRange(new ToolStripItem[] { lblStatusLeft, lblStatusRight });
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
            lblStatusLeft.Size = new Size(122, 20);
            lblStatusLeft.Text = "Tài khoản: Admin";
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
