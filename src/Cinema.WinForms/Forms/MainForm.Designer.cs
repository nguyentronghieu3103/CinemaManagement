using Cinema.WinForms.Features.Members;
using Cinema.WinForms.Features.Orders;
using Cinema.WinForms.Features.Refunds;
using Cinema.WinForms.Features.TicketCheckIn;
using Cinema.WinForms.Features.ShiftManagement;
using Cinema.WinForms.Features.TicketSales;

namespace Cinema.WinForms.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            picBrand?.Image?.Dispose();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
        layoutMain = new TableLayoutPanel();
        pnlNavigation = new Panel();
        pnlMenu = new Panel();
        menuNavigation = new ToolStrip();
        navTicketSales = new ToolStripButton();
        navTicketCheck = new ToolStripButton();
        navMembers = new ToolStripButton();
        navInvoices = new ToolStripButton();
        navShifts = new ToolStripButton();
        pnlRail = new Panel();
        pnlNavStripe = new Panel();
        pnlBrand = new Panel();
        lblBrand = new Label();
        picBrand = new PictureBox();
        layoutHeader = new TableLayoutPanel();
        lblOperator = new Label();
        lblClock = new Label();
        pnlHeaderDivider = new Panel();
        btnLogout = new Button();
        pnlWorkspace = new Panel();
        showtimeSelectionView = new ShowtimeSelectionView();
        seatSelectionView = new SeatSelectionView();
        concessionSelectionView = new ConcessionSelectionView();
        paymentView = new PaymentView();
        saleCompletionView = new SaleCompletionView();
        shiftManagementView = new ShiftManagementView();
        shiftHandoverView = new ShiftHandoverView();
        memberListView = new MemberListView();
        memberDetailsView = new MemberDetailsView();
        memberEditView = new MemberEditView();
        memberRegistrationView = new MemberRegistrationView();
        orderListView = new OrderListView();
        orderDetailsView = new OrderDetailsView();
        refundRequestView = new RefundRequestView();
        checkInSessionView = new CheckInSessionView();
        ticketScannerView = new TicketScannerView();
        ticketScanResultView = new TicketScanResultView();
        checkInHistoryView = new CheckInHistoryView();
        clockTimer = new System.Windows.Forms.Timer(components);
        layoutMain.SuspendLayout();
        pnlNavigation.SuspendLayout();
        pnlMenu.SuspendLayout();
        menuNavigation.SuspendLayout();
        pnlRail.SuspendLayout();
        pnlBrand.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)picBrand).BeginInit();
        layoutHeader.SuspendLayout();
        pnlWorkspace.SuspendLayout();
        SuspendLayout();
        // 
        // layoutMain
        // 
        layoutMain.ColumnCount = 2;
        layoutMain.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 212F));
        layoutMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutMain.Controls.Add(pnlNavigation, 0, 0);
        layoutMain.Controls.Add(layoutHeader, 1, 0);
        layoutMain.Controls.Add(pnlWorkspace, 1, 1);
        layoutMain.Dock = DockStyle.Fill;
        layoutMain.Location = new Point(0, 0);
        layoutMain.Name = "layoutMain";
        layoutMain.RowCount = 2;
        layoutMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        layoutMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutMain.Size = new Size(1348, 782);
        layoutMain.TabIndex = 0;
        // 
        // pnlNavigation
        // 
        pnlNavigation.BackColor = Color.FromArgb(30, 41, 59);
        pnlNavigation.Controls.Add(pnlMenu);
        pnlNavigation.Controls.Add(pnlBrand);
        pnlNavigation.Dock = DockStyle.Fill;
        pnlNavigation.Location = new Point(0, 0);
        pnlNavigation.Margin = new Padding(0);
        pnlNavigation.Name = "pnlNavigation";
        layoutMain.SetRowSpan(pnlNavigation, 2);
        pnlNavigation.Size = new Size(212, 782);
        pnlNavigation.TabIndex = 0;
        // 
        // pnlMenu
        // 
        pnlMenu.Controls.Add(menuNavigation);
        pnlMenu.Controls.Add(pnlRail);
        pnlMenu.Dock = DockStyle.Top;
        pnlMenu.Location = new Point(0, 70);
        pnlMenu.Name = "pnlMenu";
        pnlMenu.Size = new Size(212, 250);
        pnlMenu.TabIndex = 0;
        // 
        // menuNavigation
        // 
        menuNavigation.AccessibleName = "Điều hướng POS";
        menuNavigation.AutoSize = false;
        menuNavigation.BackColor = Color.FromArgb(30, 41, 59);
        menuNavigation.CanOverflow = false;
        menuNavigation.Dock = DockStyle.Fill;
        menuNavigation.Font = new Font("Segoe UI", 10F);
        menuNavigation.ForeColor = Color.FromArgb(241, 245, 249);
        menuNavigation.GripStyle = ToolStripGripStyle.Hidden;
        menuNavigation.ImageScalingSize = new Size(22, 22);
        menuNavigation.Items.AddRange(new ToolStripItem[] { navTicketSales, navTicketCheck, navMembers, navInvoices, navShifts });
        menuNavigation.LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow;
        menuNavigation.Location = new Point(4, 0);
        menuNavigation.Name = "menuNavigation";
        menuNavigation.Padding = new Padding(0);
        menuNavigation.Size = new Size(208, 250);
        menuNavigation.TabIndex = 0;
        menuNavigation.SizeChanged += MenuNavigation_SizeChanged;
        // 
        // navTicketSales
        // 
        navTicketSales.AutoSize = false;
        navTicketSales.BackColor = Color.FromArgb(51, 65, 85);
        navTicketSales.ForeColor = Color.FromArgb(241, 245, 249);
        navTicketSales.Image = (Image)resources.GetObject("navTicketSales.Image");
        navTicketSales.ImageAlign = ContentAlignment.MiddleLeft;
        navTicketSales.Margin = new Padding(0);
        navTicketSales.Name = "navTicketSales";
        navTicketSales.Padding = new Padding(14, 0, 0, 0);
        navTicketSales.Size = new Size(208, 48);
        navTicketSales.Text = "Bán vé";
        navTicketSales.TextAlign = ContentAlignment.MiddleLeft;
        navTicketSales.Click += NavTicketSales_Click;
        // 
        // navTicketCheck
        // 
        navTicketCheck.AutoSize = false;
        navTicketCheck.ForeColor = Color.FromArgb(241, 245, 249);
        navTicketCheck.Image = (Image)resources.GetObject("navTicketCheck.Image");
        navTicketCheck.ImageAlign = ContentAlignment.MiddleLeft;
        navTicketCheck.Margin = new Padding(0);
        navTicketCheck.Name = "navTicketCheck";
        navTicketCheck.Padding = new Padding(14, 0, 0, 0);
        navTicketCheck.Size = new Size(208, 48);
        navTicketCheck.Text = "Soát vé";
        navTicketCheck.TextAlign = ContentAlignment.MiddleLeft;
        navTicketCheck.Click += NavTicketCheck_Click;
        // 
        // navMembers
        // 
        navMembers.AutoSize = false;
        navMembers.ForeColor = Color.FromArgb(241, 245, 249);
        navMembers.Image = (Image)resources.GetObject("navMembers.Image");
        navMembers.ImageAlign = ContentAlignment.MiddleLeft;
        navMembers.Margin = new Padding(0);
        navMembers.Name = "navMembers";
        navMembers.Padding = new Padding(14, 0, 0, 0);
        navMembers.Size = new Size(208, 48);
        navMembers.Text = "Thành viên";
        navMembers.TextAlign = ContentAlignment.MiddleLeft;
        navMembers.Click += NavMembers_Click;
        // 
        // navInvoices
        // 
        navInvoices.AutoSize = false;
        navInvoices.ForeColor = Color.FromArgb(241, 245, 249);
        navInvoices.Image = (Image)resources.GetObject("navInvoices.Image");
        navInvoices.ImageAlign = ContentAlignment.MiddleLeft;
        navInvoices.Margin = new Padding(0);
        navInvoices.Name = "navInvoices";
        navInvoices.Padding = new Padding(14, 0, 0, 0);
        navInvoices.Size = new Size(208, 48);
        navInvoices.Text = "Hóa đơn && Hủy vé";
        navInvoices.TextAlign = ContentAlignment.MiddleLeft;
        navInvoices.Click += NavInvoices_Click;
        // 
        // navShifts
        // 
        navShifts.AutoSize = false;
        navShifts.ForeColor = Color.FromArgb(241, 245, 249);
        navShifts.Image = (Image)resources.GetObject("navShifts.Image");
        navShifts.ImageAlign = ContentAlignment.MiddleLeft;
        navShifts.Margin = new Padding(0);
        navShifts.Name = "navShifts";
        navShifts.Padding = new Padding(14, 0, 0, 0);
        navShifts.Size = new Size(208, 48);
        navShifts.Text = "Quản lý ca";
        navShifts.TextAlign = ContentAlignment.MiddleLeft;
        navShifts.Click += NavShifts_Click;
        // 
        // pnlRail
        // 
        pnlRail.Controls.Add(pnlNavStripe);
        pnlRail.Dock = DockStyle.Left;
        pnlRail.Location = new Point(0, 0);
        pnlRail.Name = "pnlRail";
        pnlRail.Size = new Size(4, 250);
        pnlRail.TabIndex = 1;
        // 
        // pnlNavStripe
        // 
        pnlNavStripe.BackColor = Color.FromArgb(59, 130, 246);
        pnlNavStripe.Location = new Point(0, 0);
        pnlNavStripe.Name = "pnlNavStripe";
        pnlNavStripe.Size = new Size(4, 48);
        pnlNavStripe.TabIndex = 0;
        // 
        // pnlBrand
        // 
        pnlBrand.Controls.Add(lblBrand);
        pnlBrand.Controls.Add(picBrand);
        pnlBrand.Dock = DockStyle.Top;
        pnlBrand.Location = new Point(0, 0);
        pnlBrand.Name = "pnlBrand";
        pnlBrand.Size = new Size(212, 70);
        pnlBrand.TabIndex = 1;
        // 
        // lblBrand
        // 
        lblBrand.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        lblBrand.ForeColor = Color.FromArgb(241, 245, 249);
        lblBrand.Location = new Point(62, 12);
        lblBrand.Name = "lblBrand";
        lblBrand.Size = new Size(144, 46);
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
        // layoutHeader
        // 
        layoutHeader.BackColor = Color.White;
        layoutHeader.ColumnCount = 4;
        layoutHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
        layoutHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 1F));
        layoutHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 136F));
        layoutHeader.Controls.Add(lblOperator, 0, 0);
        layoutHeader.Controls.Add(lblClock, 1, 0);
        layoutHeader.Controls.Add(pnlHeaderDivider, 2, 0);
        layoutHeader.Controls.Add(btnLogout, 3, 0);
        layoutHeader.Dock = DockStyle.Fill;
        layoutHeader.Location = new Point(212, 0);
        layoutHeader.Margin = new Padding(0);
        layoutHeader.Name = "layoutHeader";
        layoutHeader.Padding = new Padding(20, 0, 20, 0);
        layoutHeader.RowCount = 1;
        layoutHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutHeader.Size = new Size(1136, 52);
        layoutHeader.TabIndex = 0;
        // 
        // lblOperator
        // 
        lblOperator.Dock = DockStyle.Fill;
        lblOperator.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblOperator.Location = new Point(20, 0);
        lblOperator.Margin = new Padding(0);
        lblOperator.Name = "lblOperator";
        lblOperator.Size = new Size(867, 52);
        lblOperator.TabIndex = 0;
        lblOperator.TextAlign = ContentAlignment.MiddleLeft;
        lblOperator.Click += lblOperator_Click;
        // 
        // lblClock
        // 
        lblClock.AccessibleName = "Giờ địa phương";
        lblClock.Dock = DockStyle.Fill;
        lblClock.ForeColor = Color.FromArgb(51, 65, 85);
        lblClock.Location = new Point(887, 0);
        lblClock.Margin = new Padding(0);
        lblClock.Name = "lblClock";
        lblClock.Size = new Size(92, 52);
        lblClock.TabIndex = 1;
        lblClock.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // pnlHeaderDivider
        // 
        pnlHeaderDivider.BackColor = Color.FromArgb(226, 232, 240);
        pnlHeaderDivider.Dock = DockStyle.Fill;
        pnlHeaderDivider.Location = new Point(979, 15);
        pnlHeaderDivider.Margin = new Padding(0, 15, 0, 15);
        pnlHeaderDivider.Name = "pnlHeaderDivider";
        pnlHeaderDivider.Size = new Size(1, 22);
        pnlHeaderDivider.TabIndex = 2;
        // 
        // btnLogout
        // 
        btnLogout.BackColor = Color.White;
        btnLogout.Cursor = Cursors.Hand;
        btnLogout.Dock = DockStyle.Fill;
        btnLogout.Enabled = false;
        btnLogout.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        btnLogout.FlatStyle = FlatStyle.Flat;
        btnLogout.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnLogout.ForeColor = Color.FromArgb(220, 38, 38);
        btnLogout.Location = new Point(992, 9);
        btnLogout.Margin = new Padding(12, 9, 0, 9);
        btnLogout.Name = "btnLogout";
        btnLogout.Size = new Size(124, 34);
        btnLogout.TabIndex = 3;
        btnLogout.Text = "\u23fb  Đăng xuất";
        btnLogout.UseVisualStyleBackColor = false;
        // 
        // pnlWorkspace
        // 
        pnlWorkspace.Controls.Add(showtimeSelectionView);
        pnlWorkspace.Controls.Add(seatSelectionView);
        pnlWorkspace.Controls.Add(concessionSelectionView);
        pnlWorkspace.Controls.Add(paymentView);
        pnlWorkspace.Controls.Add(saleCompletionView);
        pnlWorkspace.Controls.Add(shiftManagementView);
        pnlWorkspace.Controls.Add(shiftHandoverView);
        pnlWorkspace.Controls.Add(memberListView);
        pnlWorkspace.Controls.Add(memberDetailsView);
        pnlWorkspace.Controls.Add(memberEditView);
        pnlWorkspace.Controls.Add(memberRegistrationView);
        pnlWorkspace.Controls.Add(orderListView);
        pnlWorkspace.Controls.Add(orderDetailsView);
        pnlWorkspace.Controls.Add(refundRequestView);
        pnlWorkspace.Controls.Add(checkInSessionView);
        pnlWorkspace.Controls.Add(ticketScannerView);
        pnlWorkspace.Controls.Add(ticketScanResultView);
        pnlWorkspace.Controls.Add(checkInHistoryView);
        pnlWorkspace.Dock = DockStyle.Fill;
        pnlWorkspace.Location = new Point(212, 52);
        pnlWorkspace.Margin = new Padding(0);
        pnlWorkspace.Name = "pnlWorkspace";
        pnlWorkspace.Size = new Size(1136, 730);
        pnlWorkspace.TabIndex = 1;
        // 
        // showtimeSelectionView
        // 
        showtimeSelectionView.BackColor = Color.FromArgb(241, 245, 249);
        showtimeSelectionView.Dock = DockStyle.Fill;
        showtimeSelectionView.Font = new Font("Segoe UI", 10F);
        showtimeSelectionView.ForeColor = Color.FromArgb(15, 23, 42);
        showtimeSelectionView.Location = new Point(0, 0);
        showtimeSelectionView.Margin = new Padding(0);
        showtimeSelectionView.Name = "showtimeSelectionView";
        showtimeSelectionView.Size = new Size(1136, 730);
        showtimeSelectionView.TabIndex = 1;
        // 
        // seatSelectionView
        // 
        seatSelectionView.BackColor = Color.FromArgb(241, 245, 249);
        seatSelectionView.Dock = DockStyle.Fill;
        seatSelectionView.Font = new Font("Segoe UI", 9F);
        seatSelectionView.ForeColor = Color.FromArgb(15, 23, 42);
        seatSelectionView.Location = new Point(0, 0);
        seatSelectionView.Margin = new Padding(0);
        seatSelectionView.Name = "seatSelectionView";
        seatSelectionView.Size = new Size(1136, 730);
        seatSelectionView.TabIndex = 2;
        seatSelectionView.Visible = false;
        // 
        // concessionSelectionView
        // 
        concessionSelectionView.BackColor = Color.FromArgb(241, 245, 249);
        concessionSelectionView.Dock = DockStyle.Fill;
        concessionSelectionView.Font = new Font("Segoe UI", 9F);
        concessionSelectionView.ForeColor = Color.FromArgb(15, 23, 42);
        concessionSelectionView.Location = new Point(0, 0);
        concessionSelectionView.Margin = new Padding(0);
        concessionSelectionView.Name = "concessionSelectionView";
        concessionSelectionView.Size = new Size(1136, 730);
        concessionSelectionView.TabIndex = 3;
        concessionSelectionView.Visible = false;
        // 
        // paymentView
        // 
        paymentView.AutoValidate = AutoValidate.Disable;
        paymentView.BackColor = Color.FromArgb(241, 245, 249);
        paymentView.Dock = DockStyle.Fill;
        paymentView.Font = new Font("Segoe UI", 9F);
        paymentView.ForeColor = Color.FromArgb(15, 23, 42);
        paymentView.Location = new Point(0, 0);
        paymentView.Margin = new Padding(0);
        paymentView.Name = "paymentView";
        paymentView.Size = new Size(1136, 730);
        paymentView.TabIndex = 4;
        paymentView.Visible = false;
        // 
        // saleCompletionView
        // 
        saleCompletionView.BackColor = Color.FromArgb(241, 245, 249);
        saleCompletionView.Dock = DockStyle.Fill;
        saleCompletionView.Font = new Font("Segoe UI", 10F);
        saleCompletionView.ForeColor = Color.FromArgb(15, 23, 42);
        saleCompletionView.Location = new Point(0, 0);
        saleCompletionView.Margin = new Padding(0);
        saleCompletionView.Name = "saleCompletionView";
        saleCompletionView.Size = new Size(1136, 730);
        saleCompletionView.TabIndex = 5;
        saleCompletionView.Visible = false;
        // 
        // shiftManagementView
        // 
        shiftManagementView.BackColor = Color.FromArgb(241, 245, 249);
        shiftManagementView.Dock = DockStyle.Fill;
        shiftManagementView.Font = new Font("Segoe UI", 10F);
        shiftManagementView.ForeColor = Color.FromArgb(15, 23, 42);
        shiftManagementView.Location = new Point(0, 0);
        shiftManagementView.Margin = new Padding(0);
        shiftManagementView.Name = "shiftManagementView";
        shiftManagementView.Size = new Size(1136, 730);
        shiftManagementView.TabIndex = 1;
        shiftManagementView.Visible = false;
        // 
        // shiftHandoverView
        // 
        shiftHandoverView.BackColor = Color.FromArgb(241, 245, 249);
        shiftHandoverView.Dock = DockStyle.Fill;
        shiftHandoverView.Font = new Font("Segoe UI", 10F);
        shiftHandoverView.ForeColor = Color.FromArgb(15, 23, 42);
        shiftHandoverView.Location = new Point(0, 0);
        shiftHandoverView.Margin = new Padding(0);
        shiftHandoverView.Name = "shiftHandoverView";
        shiftHandoverView.Size = new Size(1136, 730);
        shiftHandoverView.TabIndex = 2;
        shiftHandoverView.Visible = false;
        // 
        // memberListView
        // 
        memberListView.BackColor = Color.FromArgb(241, 245, 249);
        memberListView.Dock = DockStyle.Fill;
        memberListView.Font = new Font("Segoe UI", 9F);
        memberListView.ForeColor = Color.FromArgb(15, 23, 42);
        memberListView.Location = new Point(0, 0);
        memberListView.Margin = new Padding(0);
        memberListView.Name = "memberListView";
        memberListView.Size = new Size(1136, 730);
        memberListView.TabIndex = 3;
        memberListView.Visible = false;
        // 
        // memberDetailsView
        // 
        memberDetailsView.BackColor = Color.FromArgb(241, 245, 249);
        memberDetailsView.Dock = DockStyle.Fill;
        memberDetailsView.Font = new Font("Segoe UI", 9F);
        memberDetailsView.ForeColor = Color.FromArgb(15, 23, 42);
        memberDetailsView.Location = new Point(0, 0);
        memberDetailsView.Margin = new Padding(0);
        memberDetailsView.Name = "memberDetailsView";
        memberDetailsView.Size = new Size(1136, 730);
        memberDetailsView.TabIndex = 4;
        memberDetailsView.Visible = false;
        // 
        // memberEditView
        // 
        memberEditView.BackColor = Color.FromArgb(241, 245, 249);
        memberEditView.Dock = DockStyle.Fill;
        memberEditView.Font = new Font("Segoe UI", 10.5F);
        memberEditView.ForeColor = Color.FromArgb(15, 23, 42);
        memberEditView.Location = new Point(0, 0);
        memberEditView.Margin = new Padding(0);
        memberEditView.Name = "memberEditView";
        memberEditView.Size = new Size(1136, 730);
        memberEditView.TabIndex = 5;
        memberEditView.Visible = false;
        // 
        // memberRegistrationView
        // 
        memberRegistrationView.BackColor = Color.FromArgb(241, 245, 249);
        memberRegistrationView.Dock = DockStyle.Fill;
        memberRegistrationView.Font = new Font("Segoe UI", 10.5F);
        memberRegistrationView.ForeColor = Color.FromArgb(15, 23, 42);
        memberRegistrationView.Location = new Point(0, 0);
        memberRegistrationView.Margin = new Padding(0);
        memberRegistrationView.Name = "memberRegistrationView";
        memberRegistrationView.Size = new Size(1136, 730);
        memberRegistrationView.TabIndex = 6;
        memberRegistrationView.Visible = false;
        // 
        // orderListView
        // 
        orderListView.BackColor = Color.FromArgb(241, 245, 249);
        orderListView.Dock = DockStyle.Fill;
        orderListView.Font = new Font("Segoe UI", 9.5F);
        orderListView.ForeColor = Color.FromArgb(15, 23, 42);
        orderListView.Location = new Point(0, 0);
        orderListView.Margin = new Padding(0);
        orderListView.Name = "orderListView";
        orderListView.Size = new Size(1136, 730);
        orderListView.TabIndex = 7;
        orderListView.Visible = false;
        // 
        // orderDetailsView
        // 
        orderDetailsView.BackColor = Color.FromArgb(241, 245, 249);
        orderDetailsView.Dock = DockStyle.Fill;
        orderDetailsView.Font = new Font("Segoe UI", 9F);
        orderDetailsView.ForeColor = Color.FromArgb(15, 23, 42);
        orderDetailsView.Location = new Point(0, 0);
        orderDetailsView.Margin = new Padding(0);
        orderDetailsView.Name = "orderDetailsView";
        orderDetailsView.Size = new Size(1136, 730);
        orderDetailsView.TabIndex = 8;
        orderDetailsView.Visible = false;
        // 
        // refundRequestView
        // 
        refundRequestView.BackColor = Color.FromArgb(241, 245, 249);
        refundRequestView.Dock = DockStyle.Fill;
        refundRequestView.Font = new Font("Segoe UI", 9.5F);
        refundRequestView.ForeColor = Color.FromArgb(15, 23, 42);
        refundRequestView.Location = new Point(0, 0);
        refundRequestView.Margin = new Padding(0);
        refundRequestView.Name = "refundRequestView";
        refundRequestView.Size = new Size(1136, 730);
        refundRequestView.TabIndex = 9;
        refundRequestView.Visible = false;
        // 
        // checkInSessionView
        // 
        checkInSessionView.BackColor = Color.FromArgb(241, 245, 249);
        checkInSessionView.Dock = DockStyle.Fill;
        checkInSessionView.Font = new Font("Segoe UI", 9.5F);
        checkInSessionView.ForeColor = Color.FromArgb(15, 23, 42);
        checkInSessionView.Location = new Point(0, 0);
        checkInSessionView.Margin = new Padding(0);
        checkInSessionView.Name = "checkInSessionView";
        checkInSessionView.Size = new Size(1136, 730);
        checkInSessionView.TabIndex = 10;
        checkInSessionView.Visible = false;
        // 
        // ticketScannerView
        // 
        ticketScannerView.BackColor = Color.FromArgb(241, 245, 249);
        ticketScannerView.Dock = DockStyle.Fill;
        ticketScannerView.Font = new Font("Segoe UI", 9.5F);
        ticketScannerView.ForeColor = Color.FromArgb(15, 23, 42);
        ticketScannerView.Location = new Point(0, 0);
        ticketScannerView.Margin = new Padding(0);
        ticketScannerView.Name = "ticketScannerView";
        ticketScannerView.Size = new Size(1136, 730);
        ticketScannerView.TabIndex = 11;
        ticketScannerView.Visible = false;
        // 
        // ticketScanResultView
        // 
        ticketScanResultView.BackColor = Color.FromArgb(241, 245, 249);
        ticketScanResultView.Dock = DockStyle.Fill;
        ticketScanResultView.Font = new Font("Segoe UI", 9.5F);
        ticketScanResultView.ForeColor = Color.FromArgb(15, 23, 42);
        ticketScanResultView.Location = new Point(0, 0);
        ticketScanResultView.Margin = new Padding(0);
        ticketScanResultView.Name = "ticketScanResultView";
        ticketScanResultView.Size = new Size(1136, 730);
        ticketScanResultView.TabIndex = 12;
        ticketScanResultView.Visible = false;
        // 
        // checkInHistoryView
        // 
        checkInHistoryView.BackColor = Color.FromArgb(241, 245, 249);
        checkInHistoryView.Dock = DockStyle.Fill;
        checkInHistoryView.Font = new Font("Segoe UI", 9F);
        checkInHistoryView.ForeColor = Color.FromArgb(15, 23, 42);
        checkInHistoryView.Location = new Point(0, 0);
        checkInHistoryView.Margin = new Padding(0);
        checkInHistoryView.Name = "checkInHistoryView";
        checkInHistoryView.Size = new Size(1136, 730);
        checkInHistoryView.TabIndex = 13;
        checkInHistoryView.Visible = false;
        // 
        // clockTimer
        // 
        clockTimer.Interval = 1000;
        clockTimer.Tick += ClockTimer_Tick;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(241, 245, 249);
        ClientSize = new Size(1348, 782);
        Controls.Add(layoutMain);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(15, 23, 42);
        MinimumSize = new Size(850, 620);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "STORYLINE · Cinema POS";
        layoutMain.ResumeLayout(false);
        pnlNavigation.ResumeLayout(false);
        pnlMenu.ResumeLayout(false);
        menuNavigation.ResumeLayout(false);
        menuNavigation.PerformLayout();
        pnlRail.ResumeLayout(false);
        pnlBrand.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)picBrand).EndInit();
        layoutHeader.ResumeLayout(false);
        pnlWorkspace.ResumeLayout(false);
        ResumeLayout(false);
    }

    private TableLayoutPanel layoutMain;
    private Panel pnlNavigation;
    private Panel pnlBrand;
    private PictureBox picBrand;
    private Label lblBrand;
    private Panel pnlMenu;
    private Panel pnlRail;
    private Panel pnlNavStripe;
    private ToolStrip menuNavigation;
    private ToolStripButton navTicketSales;
    private ToolStripButton navTicketCheck;
    private ToolStripButton navMembers;
    private ToolStripButton navInvoices;
    private ToolStripButton navShifts;
    private TableLayoutPanel layoutHeader;
    private Label lblOperator;
    private Label lblClock;
    private Panel pnlHeaderDivider;
    private Button btnLogout;
    private Panel pnlWorkspace;
    private ShowtimeSelectionView showtimeSelectionView;
    private SeatSelectionView seatSelectionView;
    private ConcessionSelectionView concessionSelectionView;
    private PaymentView paymentView;
    private SaleCompletionView saleCompletionView;
    private ShiftManagementView shiftManagementView;
    private ShiftHandoverView shiftHandoverView;
    private MemberListView memberListView;
    private MemberDetailsView memberDetailsView;
    private MemberEditView memberEditView;
    private MemberRegistrationView memberRegistrationView;
    private OrderListView orderListView;
    private OrderDetailsView orderDetailsView;
    private RefundRequestView refundRequestView;
    private CheckInSessionView checkInSessionView;
    private TicketScannerView ticketScannerView;
    private TicketScanResultView ticketScanResultView;
    private CheckInHistoryView checkInHistoryView;
    private System.Windows.Forms.Timer clockTimer;
}
