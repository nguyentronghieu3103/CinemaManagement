namespace Cinema.WinForms.Features.ShiftManagement;

partial class ShiftHandoverView
{
    private void InitializeComponent()
    {
        pnlViewport = new Panel();
        layoutPage = new TableLayoutPanel();
        layoutHeading = new TableLayoutPanel();
        lblTitle = new Label();
        lblShiftDetails = new Label();
        layoutCards = new TableLayoutPanel();
        pnlSystemCash = new Panel();
        layoutSystemCash = new TableLayoutPanel();
        lblSystemCashTitle = new Label();
        pnlSystemTitleDivider = new Panel();
        lblOpeningCashCaption = new Label();
        lblOpeningCashValue = new Label();
        pnlOpeningCashDivider = new Panel();
        lblCashReceivedCaption = new Label();
        lblCashReceivedValue = new Label();
        pnlCashReceivedDivider = new Panel();
        lblCashRefundCaption = new Label();
        lblCashRefundValue = new Label();
        pnlCashRefundDivider = new Panel();
        layoutExpectedCash = new TableLayoutPanel();
        lblExpectedCashCaption = new Label();
        lblExpectedCashValue = new Label();
        pnlCashCount = new Panel();
        layoutCashCount = new TableLayoutPanel();
        lblCashCountTitle = new Label();
        pnlDenominations = new Panel();
        layoutDenominations = new TableLayoutPanel();
        lblDenominationHeader = new Label();
        lblBillCountHeader = new Label();
        lblAmountHeader = new Label();
        lblDenomination500000 = new Label();
        layoutBills500000 = new TableLayoutPanel();
        txtBills500000 = new TextBox();
        lblAmount500000 = new Label();
        lblDenomination200000 = new Label();
        layoutBills200000 = new TableLayoutPanel();
        txtBills200000 = new TextBox();
        lblAmount200000 = new Label();
        lblDenomination100000 = new Label();
        layoutBills100000 = new TableLayoutPanel();
        txtBills100000 = new TextBox();
        lblAmount100000 = new Label();
        lblDenomination50000 = new Label();
        layoutBills50000 = new TableLayoutPanel();
        txtBills50000 = new TextBox();
        lblAmount50000 = new Label();
        lblDenomination20000 = new Label();
        layoutBills20000 = new TableLayoutPanel();
        txtBills20000 = new TextBox();
        lblAmount20000 = new Label();
        lblDenomination10000 = new Label();
        layoutBills10000 = new TableLayoutPanel();
        txtBills10000 = new TextBox();
        lblAmount10000 = new Label();
        lblDenomination5000 = new Label();
        layoutBills5000 = new TableLayoutPanel();
        txtBills5000 = new TextBox();
        lblAmount5000 = new Label();
        lblDenomination2000 = new Label();
        layoutBills2000 = new TableLayoutPanel();
        txtBills2000 = new TextBox();
        lblAmount2000 = new Label();
        lblDenomination1000 = new Label();
        layoutBills1000 = new TableLayoutPanel();
        txtBills1000 = new TextBox();
        lblAmount1000 = new Label();
        layoutCountedCash = new TableLayoutPanel();
        lblCountedCashCaption = new Label();
        lblCountedCashValue = new Label();
        lblVariance = new Label();
        layoutHandoverNote = new TableLayoutPanel();
        lblHandoverNote = new Label();
        txtHandoverNote = new TextBox();
        pnlFooter = new Panel();
        layoutFooter = new TableLayoutPanel();
        btnBackToOverview = new Button();
        btnSubmitHandover = new Button();
        pnlViewport.SuspendLayout();
        layoutPage.SuspendLayout();
        layoutHeading.SuspendLayout();
        layoutCards.SuspendLayout();
        pnlSystemCash.SuspendLayout();
        layoutSystemCash.SuspendLayout();
        layoutExpectedCash.SuspendLayout();
        pnlCashCount.SuspendLayout();
        layoutCashCount.SuspendLayout();
        pnlDenominations.SuspendLayout();
        layoutDenominations.SuspendLayout();
        layoutBills500000.SuspendLayout();
        layoutBills200000.SuspendLayout();
        layoutBills100000.SuspendLayout();
        layoutBills50000.SuspendLayout();
        layoutBills20000.SuspendLayout();
        layoutBills10000.SuspendLayout();
        layoutBills5000.SuspendLayout();
        layoutBills2000.SuspendLayout();
        layoutBills1000.SuspendLayout();
        layoutCountedCash.SuspendLayout();
        layoutHandoverNote.SuspendLayout();
        pnlFooter.SuspendLayout();
        layoutFooter.SuspendLayout();
        SuspendLayout();
        // 
        // pnlViewport
        // 
        pnlViewport.AutoScroll = true;
        pnlViewport.AutoScrollMinSize = new Size(1000, 662);
        pnlViewport.Controls.Add(layoutPage);
        pnlViewport.Dock = DockStyle.Fill;
        pnlViewport.Location = new Point(0, 0);
        pnlViewport.Margin = new Padding(0);
        pnlViewport.Name = "pnlViewport";
        pnlViewport.Size = new Size(1136, 730);
        pnlViewport.TabIndex = 0;
        // 
        // layoutPage
        // 
        layoutPage.ColumnCount = 1;
        layoutPage.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutPage.Controls.Add(layoutHeading, 0, 0);
        layoutPage.Controls.Add(layoutCards, 0, 1);
        layoutPage.Controls.Add(pnlFooter, 0, 2);
        layoutPage.Dock = DockStyle.Fill;
        layoutPage.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutPage.Location = new Point(0, 0);
        layoutPage.Margin = new Padding(0);
        layoutPage.MinimumSize = new Size(1000, 662);
        layoutPage.Name = "layoutPage";
        layoutPage.RowCount = 3;
        layoutPage.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
        layoutPage.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutPage.RowStyles.Add(new RowStyle(SizeType.Absolute, 69F));
        layoutPage.Size = new Size(1136, 730);
        layoutPage.TabIndex = 0;
        // 
        // layoutHeading
        // 
        layoutHeading.ColumnCount = 1;
        layoutHeading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutHeading.Controls.Add(lblTitle, 0, 0);
        layoutHeading.Controls.Add(lblShiftDetails, 0, 1);
        layoutHeading.Dock = DockStyle.Fill;
        layoutHeading.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutHeading.Location = new Point(19, 10);
        layoutHeading.Margin = new Padding(19, 10, 16, 0);
        layoutHeading.Name = "layoutHeading";
        layoutHeading.RowCount = 2;
        layoutHeading.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
        layoutHeading.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        layoutHeading.Size = new Size(1101, 80);
        layoutHeading.TabIndex = 0;
        // 
        // lblTitle
        // 
        lblTitle.Dock = DockStyle.Fill;
        lblTitle.Font = new Font("Segoe UI", 19.5F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Margin = new Padding(0);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(1101, 46);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Kết ca & bàn giao";
        lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblTitle.UseMnemonic = false;
        // 
        // lblShiftDetails
        // 
        lblShiftDetails.Dock = DockStyle.Fill;
        lblShiftDetails.Font = new Font("Segoe UI", 10.5F);
        lblShiftDetails.ForeColor = Color.FromArgb(100, 116, 139);
        lblShiftDetails.Location = new Point(0, 46);
        lblShiftDetails.Margin = new Padding(0);
        lblShiftDetails.Name = "lblShiftDetails";
        lblShiftDetails.Size = new Size(1101, 34);
        lblShiftDetails.TabIndex = 1;
        lblShiftDetails.Text = "CA-CHIEU-01 · Mở ca lúc 13:55";
        lblShiftDetails.TextAlign = ContentAlignment.MiddleLeft;
        lblShiftDetails.UseMnemonic = false;
        // 
        // layoutCards
        // 
        layoutCards.ColumnCount = 2;
        layoutCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39F));
        layoutCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 61F));
        layoutCards.Controls.Add(pnlSystemCash, 0, 0);
        layoutCards.Controls.Add(pnlCashCount, 1, 0);
        layoutCards.Dock = DockStyle.Fill;
        layoutCards.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutCards.Location = new Point(16, 90);
        layoutCards.Margin = new Padding(16, 0, 16, 16);
        layoutCards.Name = "layoutCards";
        layoutCards.RowCount = 1;
        layoutCards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutCards.Size = new Size(1104, 555);
        layoutCards.TabIndex = 1;
        // 
        // pnlSystemCash
        // 
        pnlSystemCash.BackColor = Color.FromArgb(226, 232, 240);
        pnlSystemCash.Controls.Add(layoutSystemCash);
        pnlSystemCash.Dock = DockStyle.Fill;
        pnlSystemCash.Location = new Point(0, 0);
        pnlSystemCash.Margin = new Padding(0, 0, 12, 0);
        pnlSystemCash.Name = "pnlSystemCash";
        pnlSystemCash.Padding = new Padding(1);
        pnlSystemCash.Size = new Size(418, 555);
        pnlSystemCash.TabIndex = 0;
        // 
        // layoutSystemCash
        // 
        layoutSystemCash.BackColor = Color.White;
        layoutSystemCash.ColumnCount = 2;
        layoutSystemCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
        layoutSystemCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
        layoutSystemCash.Controls.Add(lblSystemCashTitle, 0, 0);
        layoutSystemCash.Controls.Add(pnlSystemTitleDivider, 0, 1);
        layoutSystemCash.Controls.Add(lblOpeningCashCaption, 0, 2);
        layoutSystemCash.Controls.Add(lblOpeningCashValue, 1, 2);
        layoutSystemCash.Controls.Add(pnlOpeningCashDivider, 0, 3);
        layoutSystemCash.Controls.Add(lblCashReceivedCaption, 0, 4);
        layoutSystemCash.Controls.Add(lblCashReceivedValue, 1, 4);
        layoutSystemCash.Controls.Add(pnlCashReceivedDivider, 0, 5);
        layoutSystemCash.Controls.Add(lblCashRefundCaption, 0, 6);
        layoutSystemCash.Controls.Add(lblCashRefundValue, 1, 6);
        layoutSystemCash.Controls.Add(pnlCashRefundDivider, 0, 7);
        layoutSystemCash.Controls.Add(layoutExpectedCash, 0, 9);
        layoutSystemCash.Dock = DockStyle.Fill;
        layoutSystemCash.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutSystemCash.Location = new Point(1, 1);
        layoutSystemCash.Margin = new Padding(0);
        layoutSystemCash.Name = "layoutSystemCash";
        layoutSystemCash.Padding = new Padding(13, 8, 13, 12);
        layoutSystemCash.RowCount = 11;
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 8F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
        layoutSystemCash.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutSystemCash.Size = new Size(416, 553);
        layoutSystemCash.TabIndex = 0;
        // 
        // lblSystemCashTitle
        // 
        layoutSystemCash.SetColumnSpan(lblSystemCashTitle, 2);
        lblSystemCashTitle.Dock = DockStyle.Fill;
        lblSystemCashTitle.Font = new Font("Segoe UI", 14.5F, FontStyle.Bold);
        lblSystemCashTitle.Location = new Point(13, 8);
        lblSystemCashTitle.Margin = new Padding(0);
        lblSystemCashTitle.Name = "lblSystemCashTitle";
        lblSystemCashTitle.Size = new Size(390, 43);
        lblSystemCashTitle.TabIndex = 0;
        lblSystemCashTitle.Text = "Tiền mặt theo hệ thống";
        lblSystemCashTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblSystemCashTitle.UseMnemonic = false;
        // 
        // pnlSystemTitleDivider
        // 
        pnlSystemTitleDivider.BackColor = Color.FromArgb(226, 232, 240);
        layoutSystemCash.SetColumnSpan(pnlSystemTitleDivider, 2);
        pnlSystemTitleDivider.Dock = DockStyle.Fill;
        pnlSystemTitleDivider.Location = new Point(13, 51);
        pnlSystemTitleDivider.Margin = new Padding(0);
        pnlSystemTitleDivider.Name = "pnlSystemTitleDivider";
        pnlSystemTitleDivider.Size = new Size(390, 1);
        pnlSystemTitleDivider.TabIndex = 1;
        // 
        // lblOpeningCashCaption
        // 
        lblOpeningCashCaption.Dock = DockStyle.Fill;
        lblOpeningCashCaption.Location = new Point(13, 52);
        lblOpeningCashCaption.Margin = new Padding(0);
        lblOpeningCashCaption.Name = "lblOpeningCashCaption";
        lblOpeningCashCaption.Padding = new Padding(6, 0, 0, 0);
        lblOpeningCashCaption.Size = new Size(210, 44);
        lblOpeningCashCaption.TabIndex = 2;
        lblOpeningCashCaption.Text = "Quỹ đầu ca";
        lblOpeningCashCaption.TextAlign = ContentAlignment.MiddleLeft;
        lblOpeningCashCaption.UseMnemonic = false;
        // 
        // lblOpeningCashValue
        // 
        lblOpeningCashValue.Dock = DockStyle.Fill;
        lblOpeningCashValue.Location = new Point(223, 52);
        lblOpeningCashValue.Margin = new Padding(0);
        lblOpeningCashValue.Name = "lblOpeningCashValue";
        lblOpeningCashValue.Padding = new Padding(0, 0, 6, 0);
        lblOpeningCashValue.Size = new Size(180, 44);
        lblOpeningCashValue.TabIndex = 3;
        lblOpeningCashValue.Text = "2.000.000 đ";
        lblOpeningCashValue.TextAlign = ContentAlignment.MiddleRight;
        lblOpeningCashValue.UseMnemonic = false;
        // 
        // pnlOpeningCashDivider
        // 
        pnlOpeningCashDivider.BackColor = Color.FromArgb(226, 232, 240);
        layoutSystemCash.SetColumnSpan(pnlOpeningCashDivider, 2);
        pnlOpeningCashDivider.Dock = DockStyle.Fill;
        pnlOpeningCashDivider.Location = new Point(13, 96);
        pnlOpeningCashDivider.Margin = new Padding(0);
        pnlOpeningCashDivider.Name = "pnlOpeningCashDivider";
        pnlOpeningCashDivider.Size = new Size(390, 1);
        pnlOpeningCashDivider.TabIndex = 4;
        // 
        // lblCashReceivedCaption
        // 
        lblCashReceivedCaption.Dock = DockStyle.Fill;
        lblCashReceivedCaption.Location = new Point(13, 97);
        lblCashReceivedCaption.Margin = new Padding(0);
        lblCashReceivedCaption.Name = "lblCashReceivedCaption";
        lblCashReceivedCaption.Padding = new Padding(6, 0, 0, 0);
        lblCashReceivedCaption.Size = new Size(210, 44);
        lblCashReceivedCaption.TabIndex = 5;
        lblCashReceivedCaption.Text = "Tiền mặt đã thu";
        lblCashReceivedCaption.TextAlign = ContentAlignment.MiddleLeft;
        lblCashReceivedCaption.UseMnemonic = false;
        // 
        // lblCashReceivedValue
        // 
        lblCashReceivedValue.Dock = DockStyle.Fill;
        lblCashReceivedValue.Location = new Point(223, 97);
        lblCashReceivedValue.Margin = new Padding(0);
        lblCashReceivedValue.Name = "lblCashReceivedValue";
        lblCashReceivedValue.Padding = new Padding(0, 0, 6, 0);
        lblCashReceivedValue.Size = new Size(180, 44);
        lblCashReceivedValue.TabIndex = 6;
        lblCashReceivedValue.Text = "8.500.000 đ";
        lblCashReceivedValue.TextAlign = ContentAlignment.MiddleRight;
        lblCashReceivedValue.UseMnemonic = false;
        // 
        // pnlCashReceivedDivider
        // 
        pnlCashReceivedDivider.BackColor = Color.FromArgb(226, 232, 240);
        layoutSystemCash.SetColumnSpan(pnlCashReceivedDivider, 2);
        pnlCashReceivedDivider.Dock = DockStyle.Fill;
        pnlCashReceivedDivider.Location = new Point(13, 141);
        pnlCashReceivedDivider.Margin = new Padding(0);
        pnlCashReceivedDivider.Name = "pnlCashReceivedDivider";
        pnlCashReceivedDivider.Size = new Size(390, 1);
        pnlCashReceivedDivider.TabIndex = 7;
        // 
        // lblCashRefundCaption
        // 
        lblCashRefundCaption.Dock = DockStyle.Fill;
        lblCashRefundCaption.Location = new Point(13, 142);
        lblCashRefundCaption.Margin = new Padding(0);
        lblCashRefundCaption.Name = "lblCashRefundCaption";
        lblCashRefundCaption.Padding = new Padding(6, 0, 0, 0);
        lblCashRefundCaption.Size = new Size(210, 44);
        lblCashRefundCaption.TabIndex = 8;
        lblCashRefundCaption.Text = "Hoàn tiền mặt";
        lblCashRefundCaption.TextAlign = ContentAlignment.MiddleLeft;
        lblCashRefundCaption.UseMnemonic = false;
        // 
        // lblCashRefundValue
        // 
        lblCashRefundValue.Dock = DockStyle.Fill;
        lblCashRefundValue.Location = new Point(223, 142);
        lblCashRefundValue.Margin = new Padding(0);
        lblCashRefundValue.Name = "lblCashRefundValue";
        lblCashRefundValue.Padding = new Padding(0, 0, 6, 0);
        lblCashRefundValue.Size = new Size(180, 44);
        lblCashRefundValue.TabIndex = 9;
        lblCashRefundValue.Text = "−180.000 đ";
        lblCashRefundValue.TextAlign = ContentAlignment.MiddleRight;
        lblCashRefundValue.UseMnemonic = false;
        // 
        // pnlCashRefundDivider
        // 
        pnlCashRefundDivider.BackColor = Color.FromArgb(226, 232, 240);
        layoutSystemCash.SetColumnSpan(pnlCashRefundDivider, 2);
        pnlCashRefundDivider.Dock = DockStyle.Fill;
        pnlCashRefundDivider.Location = new Point(13, 186);
        pnlCashRefundDivider.Margin = new Padding(0);
        pnlCashRefundDivider.Name = "pnlCashRefundDivider";
        pnlCashRefundDivider.Size = new Size(390, 1);
        pnlCashRefundDivider.TabIndex = 10;
        // 
        // layoutExpectedCash
        // 
        layoutExpectedCash.BackColor = Color.FromArgb(219, 234, 254);
        layoutExpectedCash.ColumnCount = 2;
        layoutSystemCash.SetColumnSpan(layoutExpectedCash, 2);
        layoutExpectedCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        layoutExpectedCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        layoutExpectedCash.Controls.Add(lblExpectedCashCaption, 0, 0);
        layoutExpectedCash.Controls.Add(lblExpectedCashValue, 1, 0);
        layoutExpectedCash.Dock = DockStyle.Fill;
        layoutExpectedCash.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutExpectedCash.Location = new Point(13, 195);
        layoutExpectedCash.Margin = new Padding(0);
        layoutExpectedCash.Name = "layoutExpectedCash";
        layoutExpectedCash.Padding = new Padding(8, 0, 8, 0);
        layoutExpectedCash.RowCount = 1;
        layoutExpectedCash.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutExpectedCash.Size = new Size(390, 48);
        layoutExpectedCash.TabIndex = 11;
        // 
        // lblExpectedCashCaption
        // 
        lblExpectedCashCaption.Dock = DockStyle.Fill;
        lblExpectedCashCaption.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        lblExpectedCashCaption.ForeColor = Color.FromArgb(37, 99, 235);
        lblExpectedCashCaption.Location = new Point(8, 0);
        lblExpectedCashCaption.Margin = new Padding(0);
        lblExpectedCashCaption.Name = "lblExpectedCashCaption";
        lblExpectedCashCaption.Size = new Size(187, 48);
        lblExpectedCashCaption.TabIndex = 0;
        lblExpectedCashCaption.Text = "Tiền mặt dự kiến";
        lblExpectedCashCaption.TextAlign = ContentAlignment.MiddleLeft;
        lblExpectedCashCaption.UseMnemonic = false;
        // 
        // lblExpectedCashValue
        // 
        lblExpectedCashValue.Dock = DockStyle.Fill;
        lblExpectedCashValue.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
        lblExpectedCashValue.ForeColor = Color.FromArgb(37, 99, 235);
        lblExpectedCashValue.Location = new Point(195, 0);
        lblExpectedCashValue.Margin = new Padding(0);
        lblExpectedCashValue.Name = "lblExpectedCashValue";
        lblExpectedCashValue.Size = new Size(187, 48);
        lblExpectedCashValue.TabIndex = 1;
        lblExpectedCashValue.Text = "10.320.000 đ";
        lblExpectedCashValue.TextAlign = ContentAlignment.MiddleRight;
        lblExpectedCashValue.UseMnemonic = false;
        // 
        // pnlCashCount
        // 
        pnlCashCount.BackColor = Color.FromArgb(226, 232, 240);
        pnlCashCount.Controls.Add(layoutCashCount);
        pnlCashCount.Dock = DockStyle.Fill;
        pnlCashCount.Location = new Point(430, 0);
        pnlCashCount.Margin = new Padding(0);
        pnlCashCount.Name = "pnlCashCount";
        pnlCashCount.Padding = new Padding(1);
        pnlCashCount.Size = new Size(674, 555);
        pnlCashCount.TabIndex = 1;
        // 
        // layoutCashCount
        // 
        layoutCashCount.BackColor = Color.White;
        layoutCashCount.ColumnCount = 1;
        layoutCashCount.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutCashCount.Controls.Add(lblCashCountTitle, 0, 0);
        layoutCashCount.Controls.Add(pnlDenominations, 0, 1);
        layoutCashCount.Controls.Add(lblVariance, 0, 2);
        layoutCashCount.Controls.Add(layoutHandoverNote, 0, 3);
        layoutCashCount.Dock = DockStyle.Fill;
        layoutCashCount.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutCashCount.Location = new Point(1, 1);
        layoutCashCount.Margin = new Padding(0);
        layoutCashCount.Name = "layoutCashCount";
        layoutCashCount.Padding = new Padding(12, 8, 12, 10);
        layoutCashCount.RowCount = 4;
        layoutCashCount.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
        layoutCashCount.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutCashCount.RowStyles.Add(new RowStyle(SizeType.Absolute, 47F));
        layoutCashCount.RowStyles.Add(new RowStyle(SizeType.Absolute, 43F));
        layoutCashCount.Size = new Size(672, 553);
        layoutCashCount.TabIndex = 0;
        // 
        // lblCashCountTitle
        // 
        lblCashCountTitle.Dock = DockStyle.Fill;
        lblCashCountTitle.Font = new Font("Segoe UI", 14.5F, FontStyle.Bold);
        lblCashCountTitle.Location = new Point(12, 8);
        lblCashCountTitle.Margin = new Padding(0);
        lblCashCountTitle.Name = "lblCashCountTitle";
        lblCashCountTitle.Size = new Size(648, 43);
        lblCashCountTitle.TabIndex = 0;
        lblCashCountTitle.Text = "Kiểm đếm tiền mặt";
        lblCashCountTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblCashCountTitle.UseMnemonic = false;
        // 
        // pnlDenominations
        // 
        pnlDenominations.BackColor = Color.FromArgb(226, 232, 240);
        pnlDenominations.Controls.Add(layoutDenominations);
        pnlDenominations.Dock = DockStyle.Fill;
        pnlDenominations.Location = new Point(12, 51);
        pnlDenominations.Margin = new Padding(0);
        pnlDenominations.Name = "pnlDenominations";
        pnlDenominations.Padding = new Padding(1);
        pnlDenominations.Size = new Size(648, 402);
        pnlDenominations.TabIndex = 1;
        // 
        // layoutDenominations
        // 
        layoutDenominations.BackColor = Color.FromArgb(226, 232, 240);
        layoutDenominations.ColumnCount = 3;
        layoutDenominations.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
        layoutDenominations.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        layoutDenominations.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39F));
        layoutDenominations.Controls.Add(lblDenominationHeader, 0, 0);
        layoutDenominations.Controls.Add(lblBillCountHeader, 1, 0);
        layoutDenominations.Controls.Add(lblAmountHeader, 2, 0);
        layoutDenominations.Controls.Add(lblDenomination500000, 0, 1);
        layoutDenominations.Controls.Add(layoutBills500000, 1, 1);
        layoutDenominations.Controls.Add(lblAmount500000, 2, 1);
        layoutDenominations.Controls.Add(lblDenomination200000, 0, 2);
        layoutDenominations.Controls.Add(layoutBills200000, 1, 2);
        layoutDenominations.Controls.Add(lblAmount200000, 2, 2);
        layoutDenominations.Controls.Add(lblDenomination100000, 0, 3);
        layoutDenominations.Controls.Add(layoutBills100000, 1, 3);
        layoutDenominations.Controls.Add(lblAmount100000, 2, 3);
        layoutDenominations.Controls.Add(lblDenomination50000, 0, 4);
        layoutDenominations.Controls.Add(layoutBills50000, 1, 4);
        layoutDenominations.Controls.Add(lblAmount50000, 2, 4);
        layoutDenominations.Controls.Add(lblDenomination20000, 0, 5);
        layoutDenominations.Controls.Add(layoutBills20000, 1, 5);
        layoutDenominations.Controls.Add(lblAmount20000, 2, 5);
        layoutDenominations.Controls.Add(lblDenomination10000, 0, 6);
        layoutDenominations.Controls.Add(layoutBills10000, 1, 6);
        layoutDenominations.Controls.Add(lblAmount10000, 2, 6);
        layoutDenominations.Controls.Add(lblDenomination5000, 0, 7);
        layoutDenominations.Controls.Add(layoutBills5000, 1, 7);
        layoutDenominations.Controls.Add(lblAmount5000, 2, 7);
        layoutDenominations.Controls.Add(lblDenomination2000, 0, 8);
        layoutDenominations.Controls.Add(layoutBills2000, 1, 8);
        layoutDenominations.Controls.Add(lblAmount2000, 2, 8);
        layoutDenominations.Controls.Add(lblDenomination1000, 0, 9);
        layoutDenominations.Controls.Add(layoutBills1000, 1, 9);
        layoutDenominations.Controls.Add(lblAmount1000, 2, 9);
        layoutDenominations.Controls.Add(layoutCountedCash, 0, 10);
        layoutDenominations.Dock = DockStyle.Fill;
        layoutDenominations.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutDenominations.Location = new Point(1, 1);
        layoutDenominations.Margin = new Padding(0);
        layoutDenominations.Name = "layoutDenominations";
        layoutDenominations.RowCount = 11;
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11F));
        layoutDenominations.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        layoutDenominations.Size = new Size(646, 400);
        layoutDenominations.TabIndex = 0;
        // 
        // lblDenominationHeader
        // 
        lblDenominationHeader.BackColor = Color.FromArgb(241, 245, 249);
        lblDenominationHeader.Dock = DockStyle.Fill;
        lblDenominationHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblDenominationHeader.ForeColor = Color.FromArgb(51, 65, 85);
        lblDenominationHeader.Location = new Point(0, 0);
        lblDenominationHeader.Margin = new Padding(0, 0, 1, 1);
        lblDenominationHeader.Name = "lblDenominationHeader";
        lblDenominationHeader.Size = new Size(231, 33);
        lblDenominationHeader.TabIndex = 0;
        lblDenominationHeader.Text = "Mệnh giá";
        lblDenominationHeader.TextAlign = ContentAlignment.MiddleCenter;
        lblDenominationHeader.UseMnemonic = false;
        // 
        // lblBillCountHeader
        // 
        lblBillCountHeader.BackColor = Color.FromArgb(241, 245, 249);
        lblBillCountHeader.Dock = DockStyle.Fill;
        lblBillCountHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblBillCountHeader.ForeColor = Color.FromArgb(51, 65, 85);
        lblBillCountHeader.Location = new Point(232, 0);
        lblBillCountHeader.Margin = new Padding(0, 0, 1, 1);
        lblBillCountHeader.Name = "lblBillCountHeader";
        lblBillCountHeader.Size = new Size(160, 33);
        lblBillCountHeader.TabIndex = 1;
        lblBillCountHeader.Text = "Số tờ";
        lblBillCountHeader.TextAlign = ContentAlignment.MiddleCenter;
        lblBillCountHeader.UseMnemonic = false;
        // 
        // lblAmountHeader
        // 
        lblAmountHeader.BackColor = Color.FromArgb(241, 245, 249);
        lblAmountHeader.Dock = DockStyle.Fill;
        lblAmountHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblAmountHeader.ForeColor = Color.FromArgb(51, 65, 85);
        lblAmountHeader.Location = new Point(393, 0);
        lblAmountHeader.Margin = new Padding(0, 0, 0, 1);
        lblAmountHeader.Name = "lblAmountHeader";
        lblAmountHeader.Size = new Size(253, 33);
        lblAmountHeader.TabIndex = 2;
        lblAmountHeader.Text = "Thành tiền";
        lblAmountHeader.TextAlign = ContentAlignment.MiddleCenter;
        lblAmountHeader.UseMnemonic = false;
        // 
        // lblDenomination500000
        // 
        lblDenomination500000.BackColor = Color.White;
        lblDenomination500000.Dock = DockStyle.Fill;
        lblDenomination500000.Location = new Point(0, 34);
        lblDenomination500000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination500000.Name = "lblDenomination500000";
        lblDenomination500000.Size = new Size(231, 35);
        lblDenomination500000.TabIndex = 3;
        lblDenomination500000.Text = "500.000 đ";
        lblDenomination500000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination500000.UseMnemonic = false;
        // 
        // layoutBills500000
        // 
        layoutBills500000.BackColor = Color.White;
        layoutBills500000.ColumnCount = 1;
        layoutBills500000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills500000.Controls.Add(txtBills500000, 0, 0);
        layoutBills500000.Dock = DockStyle.Fill;
        layoutBills500000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills500000.Location = new Point(232, 34);
        layoutBills500000.Margin = new Padding(0, 0, 1, 1);
        layoutBills500000.Name = "layoutBills500000";
        layoutBills500000.RowCount = 1;
        layoutBills500000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills500000.Size = new Size(160, 35);
        layoutBills500000.TabIndex = 4;
        // 
        // txtBills500000
        // 
        txtBills500000.AccessibleName = "Số tờ 500.000 đ";
        txtBills500000.Anchor = AnchorStyles.None;
        txtBills500000.BackColor = Color.White;
        txtBills500000.BorderStyle = BorderStyle.FixedSingle;
        txtBills500000.Font = new Font("Segoe UI", 9F);
        txtBills500000.Location = new Point(38, 4);
        txtBills500000.Margin = new Padding(0);
        txtBills500000.Name = "txtBills500000";
        txtBills500000.ReadOnly = true;
        txtBills500000.Size = new Size(84, 27);
        txtBills500000.TabIndex = 0;
        txtBills500000.TabStop = false;
        txtBills500000.Text = "16";
        txtBills500000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount500000
        // 
        lblAmount500000.BackColor = Color.White;
        lblAmount500000.Dock = DockStyle.Fill;
        lblAmount500000.Location = new Point(393, 34);
        lblAmount500000.Margin = new Padding(0, 0, 0, 1);
        lblAmount500000.Name = "lblAmount500000";
        lblAmount500000.Padding = new Padding(0, 0, 14, 0);
        lblAmount500000.Size = new Size(253, 35);
        lblAmount500000.TabIndex = 5;
        lblAmount500000.Text = "8.000.000 đ";
        lblAmount500000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount500000.UseMnemonic = false;
        // 
        // lblDenomination200000
        // 
        lblDenomination200000.BackColor = Color.White;
        lblDenomination200000.Dock = DockStyle.Fill;
        lblDenomination200000.Location = new Point(0, 70);
        lblDenomination200000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination200000.Name = "lblDenomination200000";
        lblDenomination200000.Size = new Size(231, 35);
        lblDenomination200000.TabIndex = 6;
        lblDenomination200000.Text = "200.000 đ";
        lblDenomination200000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination200000.UseMnemonic = false;
        // 
        // layoutBills200000
        // 
        layoutBills200000.BackColor = Color.White;
        layoutBills200000.ColumnCount = 1;
        layoutBills200000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills200000.Controls.Add(txtBills200000, 0, 0);
        layoutBills200000.Dock = DockStyle.Fill;
        layoutBills200000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills200000.Location = new Point(232, 70);
        layoutBills200000.Margin = new Padding(0, 0, 1, 1);
        layoutBills200000.Name = "layoutBills200000";
        layoutBills200000.RowCount = 1;
        layoutBills200000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills200000.Size = new Size(160, 35);
        layoutBills200000.TabIndex = 7;
        // 
        // txtBills200000
        // 
        txtBills200000.AccessibleName = "Số tờ 200.000 đ";
        txtBills200000.Anchor = AnchorStyles.None;
        txtBills200000.BackColor = Color.White;
        txtBills200000.BorderStyle = BorderStyle.FixedSingle;
        txtBills200000.Font = new Font("Segoe UI", 9F);
        txtBills200000.Location = new Point(38, 4);
        txtBills200000.Margin = new Padding(0);
        txtBills200000.Name = "txtBills200000";
        txtBills200000.ReadOnly = true;
        txtBills200000.Size = new Size(84, 27);
        txtBills200000.TabIndex = 0;
        txtBills200000.TabStop = false;
        txtBills200000.Text = "8";
        txtBills200000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount200000
        // 
        lblAmount200000.BackColor = Color.White;
        lblAmount200000.Dock = DockStyle.Fill;
        lblAmount200000.Location = new Point(393, 70);
        lblAmount200000.Margin = new Padding(0, 0, 0, 1);
        lblAmount200000.Name = "lblAmount200000";
        lblAmount200000.Padding = new Padding(0, 0, 14, 0);
        lblAmount200000.Size = new Size(253, 35);
        lblAmount200000.TabIndex = 8;
        lblAmount200000.Text = "1.600.000 đ";
        lblAmount200000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount200000.UseMnemonic = false;
        // 
        // lblDenomination100000
        // 
        lblDenomination100000.BackColor = Color.White;
        lblDenomination100000.Dock = DockStyle.Fill;
        lblDenomination100000.Location = new Point(0, 106);
        lblDenomination100000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination100000.Name = "lblDenomination100000";
        lblDenomination100000.Size = new Size(231, 35);
        lblDenomination100000.TabIndex = 9;
        lblDenomination100000.Text = "100.000 đ";
        lblDenomination100000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination100000.UseMnemonic = false;
        // 
        // layoutBills100000
        // 
        layoutBills100000.BackColor = Color.White;
        layoutBills100000.ColumnCount = 1;
        layoutBills100000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills100000.Controls.Add(txtBills100000, 0, 0);
        layoutBills100000.Dock = DockStyle.Fill;
        layoutBills100000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills100000.Location = new Point(232, 106);
        layoutBills100000.Margin = new Padding(0, 0, 1, 1);
        layoutBills100000.Name = "layoutBills100000";
        layoutBills100000.RowCount = 1;
        layoutBills100000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills100000.Size = new Size(160, 35);
        layoutBills100000.TabIndex = 10;
        // 
        // txtBills100000
        // 
        txtBills100000.AccessibleName = "Số tờ 100.000 đ";
        txtBills100000.Anchor = AnchorStyles.None;
        txtBills100000.BackColor = Color.White;
        txtBills100000.BorderStyle = BorderStyle.FixedSingle;
        txtBills100000.Font = new Font("Segoe UI", 9F);
        txtBills100000.Location = new Point(38, 4);
        txtBills100000.Margin = new Padding(0);
        txtBills100000.Name = "txtBills100000";
        txtBills100000.ReadOnly = true;
        txtBills100000.Size = new Size(84, 27);
        txtBills100000.TabIndex = 0;
        txtBills100000.TabStop = false;
        txtBills100000.Text = "4";
        txtBills100000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount100000
        // 
        lblAmount100000.BackColor = Color.White;
        lblAmount100000.Dock = DockStyle.Fill;
        lblAmount100000.Location = new Point(393, 106);
        lblAmount100000.Margin = new Padding(0, 0, 0, 1);
        lblAmount100000.Name = "lblAmount100000";
        lblAmount100000.Padding = new Padding(0, 0, 14, 0);
        lblAmount100000.Size = new Size(253, 35);
        lblAmount100000.TabIndex = 11;
        lblAmount100000.Text = "400.000 đ";
        lblAmount100000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount100000.UseMnemonic = false;
        // 
        // lblDenomination50000
        // 
        lblDenomination50000.BackColor = Color.White;
        lblDenomination50000.Dock = DockStyle.Fill;
        lblDenomination50000.Location = new Point(0, 142);
        lblDenomination50000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination50000.Name = "lblDenomination50000";
        lblDenomination50000.Size = new Size(231, 35);
        lblDenomination50000.TabIndex = 12;
        lblDenomination50000.Text = "50.000 đ";
        lblDenomination50000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination50000.UseMnemonic = false;
        // 
        // layoutBills50000
        // 
        layoutBills50000.BackColor = Color.White;
        layoutBills50000.ColumnCount = 1;
        layoutBills50000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills50000.Controls.Add(txtBills50000, 0, 0);
        layoutBills50000.Dock = DockStyle.Fill;
        layoutBills50000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills50000.Location = new Point(232, 142);
        layoutBills50000.Margin = new Padding(0, 0, 1, 1);
        layoutBills50000.Name = "layoutBills50000";
        layoutBills50000.RowCount = 1;
        layoutBills50000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills50000.Size = new Size(160, 35);
        layoutBills50000.TabIndex = 13;
        // 
        // txtBills50000
        // 
        txtBills50000.AccessibleName = "Số tờ 50.000 đ";
        txtBills50000.Anchor = AnchorStyles.None;
        txtBills50000.BackColor = Color.White;
        txtBills50000.BorderStyle = BorderStyle.FixedSingle;
        txtBills50000.Font = new Font("Segoe UI", 9F);
        txtBills50000.Location = new Point(38, 4);
        txtBills50000.Margin = new Padding(0);
        txtBills50000.Name = "txtBills50000";
        txtBills50000.ReadOnly = true;
        txtBills50000.Size = new Size(84, 27);
        txtBills50000.TabIndex = 0;
        txtBills50000.TabStop = false;
        txtBills50000.Text = "4";
        txtBills50000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount50000
        // 
        lblAmount50000.BackColor = Color.White;
        lblAmount50000.Dock = DockStyle.Fill;
        lblAmount50000.Location = new Point(393, 142);
        lblAmount50000.Margin = new Padding(0, 0, 0, 1);
        lblAmount50000.Name = "lblAmount50000";
        lblAmount50000.Padding = new Padding(0, 0, 14, 0);
        lblAmount50000.Size = new Size(253, 35);
        lblAmount50000.TabIndex = 14;
        lblAmount50000.Text = "200.000 đ";
        lblAmount50000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount50000.UseMnemonic = false;
        // 
        // lblDenomination20000
        // 
        lblDenomination20000.BackColor = Color.White;
        lblDenomination20000.Dock = DockStyle.Fill;
        lblDenomination20000.Location = new Point(0, 178);
        lblDenomination20000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination20000.Name = "lblDenomination20000";
        lblDenomination20000.Size = new Size(231, 35);
        lblDenomination20000.TabIndex = 15;
        lblDenomination20000.Text = "20.000 đ";
        lblDenomination20000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination20000.UseMnemonic = false;
        // 
        // layoutBills20000
        // 
        layoutBills20000.BackColor = Color.White;
        layoutBills20000.ColumnCount = 1;
        layoutBills20000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills20000.Controls.Add(txtBills20000, 0, 0);
        layoutBills20000.Dock = DockStyle.Fill;
        layoutBills20000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills20000.Location = new Point(232, 178);
        layoutBills20000.Margin = new Padding(0, 0, 1, 1);
        layoutBills20000.Name = "layoutBills20000";
        layoutBills20000.RowCount = 1;
        layoutBills20000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills20000.Size = new Size(160, 35);
        layoutBills20000.TabIndex = 16;
        // 
        // txtBills20000
        // 
        txtBills20000.AccessibleName = "Số tờ 20.000 đ";
        txtBills20000.Anchor = AnchorStyles.None;
        txtBills20000.BackColor = Color.White;
        txtBills20000.BorderStyle = BorderStyle.FixedSingle;
        txtBills20000.Font = new Font("Segoe UI", 9F);
        txtBills20000.Location = new Point(38, 4);
        txtBills20000.Margin = new Padding(0);
        txtBills20000.Name = "txtBills20000";
        txtBills20000.ReadOnly = true;
        txtBills20000.Size = new Size(84, 27);
        txtBills20000.TabIndex = 0;
        txtBills20000.TabStop = false;
        txtBills20000.Text = "3";
        txtBills20000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount20000
        // 
        lblAmount20000.BackColor = Color.White;
        lblAmount20000.Dock = DockStyle.Fill;
        lblAmount20000.Location = new Point(393, 178);
        lblAmount20000.Margin = new Padding(0, 0, 0, 1);
        lblAmount20000.Name = "lblAmount20000";
        lblAmount20000.Padding = new Padding(0, 0, 14, 0);
        lblAmount20000.Size = new Size(253, 35);
        lblAmount20000.TabIndex = 17;
        lblAmount20000.Text = "60.000 đ";
        lblAmount20000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount20000.UseMnemonic = false;
        // 
        // lblDenomination10000
        // 
        lblDenomination10000.BackColor = Color.White;
        lblDenomination10000.Dock = DockStyle.Fill;
        lblDenomination10000.Location = new Point(0, 214);
        lblDenomination10000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination10000.Name = "lblDenomination10000";
        lblDenomination10000.Size = new Size(231, 35);
        lblDenomination10000.TabIndex = 18;
        lblDenomination10000.Text = "10.000 đ";
        lblDenomination10000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination10000.UseMnemonic = false;
        // 
        // layoutBills10000
        // 
        layoutBills10000.BackColor = Color.White;
        layoutBills10000.ColumnCount = 1;
        layoutBills10000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills10000.Controls.Add(txtBills10000, 0, 0);
        layoutBills10000.Dock = DockStyle.Fill;
        layoutBills10000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills10000.Location = new Point(232, 214);
        layoutBills10000.Margin = new Padding(0, 0, 1, 1);
        layoutBills10000.Name = "layoutBills10000";
        layoutBills10000.RowCount = 1;
        layoutBills10000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills10000.Size = new Size(160, 35);
        layoutBills10000.TabIndex = 19;
        // 
        // txtBills10000
        // 
        txtBills10000.AccessibleName = "Số tờ 10.000 đ";
        txtBills10000.Anchor = AnchorStyles.None;
        txtBills10000.BackColor = Color.White;
        txtBills10000.BorderStyle = BorderStyle.FixedSingle;
        txtBills10000.Font = new Font("Segoe UI", 9F);
        txtBills10000.Location = new Point(38, 4);
        txtBills10000.Margin = new Padding(0);
        txtBills10000.Name = "txtBills10000";
        txtBills10000.ReadOnly = true;
        txtBills10000.Size = new Size(84, 27);
        txtBills10000.TabIndex = 0;
        txtBills10000.TabStop = false;
        txtBills10000.Text = "3";
        txtBills10000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount10000
        // 
        lblAmount10000.BackColor = Color.White;
        lblAmount10000.Dock = DockStyle.Fill;
        lblAmount10000.Location = new Point(393, 214);
        lblAmount10000.Margin = new Padding(0, 0, 0, 1);
        lblAmount10000.Name = "lblAmount10000";
        lblAmount10000.Padding = new Padding(0, 0, 14, 0);
        lblAmount10000.Size = new Size(253, 35);
        lblAmount10000.TabIndex = 20;
        lblAmount10000.Text = "30.000 đ";
        lblAmount10000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount10000.UseMnemonic = false;
        // 
        // lblDenomination5000
        // 
        lblDenomination5000.BackColor = Color.White;
        lblDenomination5000.Dock = DockStyle.Fill;
        lblDenomination5000.Location = new Point(0, 250);
        lblDenomination5000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination5000.Name = "lblDenomination5000";
        lblDenomination5000.Size = new Size(231, 35);
        lblDenomination5000.TabIndex = 21;
        lblDenomination5000.Text = "5.000 đ";
        lblDenomination5000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination5000.UseMnemonic = false;
        // 
        // layoutBills5000
        // 
        layoutBills5000.BackColor = Color.White;
        layoutBills5000.ColumnCount = 1;
        layoutBills5000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills5000.Controls.Add(txtBills5000, 0, 0);
        layoutBills5000.Dock = DockStyle.Fill;
        layoutBills5000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills5000.Location = new Point(232, 250);
        layoutBills5000.Margin = new Padding(0, 0, 1, 1);
        layoutBills5000.Name = "layoutBills5000";
        layoutBills5000.RowCount = 1;
        layoutBills5000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills5000.Size = new Size(160, 35);
        layoutBills5000.TabIndex = 22;
        // 
        // txtBills5000
        // 
        txtBills5000.AccessibleName = "Số tờ 5.000 đ";
        txtBills5000.Anchor = AnchorStyles.None;
        txtBills5000.BackColor = Color.White;
        txtBills5000.BorderStyle = BorderStyle.FixedSingle;
        txtBills5000.Font = new Font("Segoe UI", 9F);
        txtBills5000.Location = new Point(38, 4);
        txtBills5000.Margin = new Padding(0);
        txtBills5000.Name = "txtBills5000";
        txtBills5000.ReadOnly = true;
        txtBills5000.Size = new Size(84, 27);
        txtBills5000.TabIndex = 0;
        txtBills5000.TabStop = false;
        txtBills5000.Text = "4";
        txtBills5000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount5000
        // 
        lblAmount5000.BackColor = Color.White;
        lblAmount5000.Dock = DockStyle.Fill;
        lblAmount5000.Location = new Point(393, 250);
        lblAmount5000.Margin = new Padding(0, 0, 0, 1);
        lblAmount5000.Name = "lblAmount5000";
        lblAmount5000.Padding = new Padding(0, 0, 14, 0);
        lblAmount5000.Size = new Size(253, 35);
        lblAmount5000.TabIndex = 23;
        lblAmount5000.Text = "20.000 đ";
        lblAmount5000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount5000.UseMnemonic = false;
        // 
        // lblDenomination2000
        // 
        lblDenomination2000.BackColor = Color.White;
        lblDenomination2000.Dock = DockStyle.Fill;
        lblDenomination2000.Location = new Point(0, 286);
        lblDenomination2000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination2000.Name = "lblDenomination2000";
        lblDenomination2000.Size = new Size(231, 35);
        lblDenomination2000.TabIndex = 24;
        lblDenomination2000.Text = "2.000 đ";
        lblDenomination2000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination2000.UseMnemonic = false;
        // 
        // layoutBills2000
        // 
        layoutBills2000.BackColor = Color.White;
        layoutBills2000.ColumnCount = 1;
        layoutBills2000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills2000.Controls.Add(txtBills2000, 0, 0);
        layoutBills2000.Dock = DockStyle.Fill;
        layoutBills2000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills2000.Location = new Point(232, 286);
        layoutBills2000.Margin = new Padding(0, 0, 1, 1);
        layoutBills2000.Name = "layoutBills2000";
        layoutBills2000.RowCount = 1;
        layoutBills2000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills2000.Size = new Size(160, 35);
        layoutBills2000.TabIndex = 25;
        // 
        // txtBills2000
        // 
        txtBills2000.AccessibleName = "Số tờ 2.000 đ";
        txtBills2000.Anchor = AnchorStyles.None;
        txtBills2000.BackColor = Color.White;
        txtBills2000.BorderStyle = BorderStyle.FixedSingle;
        txtBills2000.Font = new Font("Segoe UI", 9F);
        txtBills2000.Location = new Point(38, 4);
        txtBills2000.Margin = new Padding(0);
        txtBills2000.Name = "txtBills2000";
        txtBills2000.ReadOnly = true;
        txtBills2000.Size = new Size(84, 27);
        txtBills2000.TabIndex = 0;
        txtBills2000.TabStop = false;
        txtBills2000.Text = "4";
        txtBills2000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount2000
        // 
        lblAmount2000.BackColor = Color.White;
        lblAmount2000.Dock = DockStyle.Fill;
        lblAmount2000.Location = new Point(393, 286);
        lblAmount2000.Margin = new Padding(0, 0, 0, 1);
        lblAmount2000.Name = "lblAmount2000";
        lblAmount2000.Padding = new Padding(0, 0, 14, 0);
        lblAmount2000.Size = new Size(253, 35);
        lblAmount2000.TabIndex = 26;
        lblAmount2000.Text = "8.000 đ";
        lblAmount2000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount2000.UseMnemonic = false;
        // 
        // lblDenomination1000
        // 
        lblDenomination1000.BackColor = Color.White;
        lblDenomination1000.Dock = DockStyle.Fill;
        lblDenomination1000.Location = new Point(0, 322);
        lblDenomination1000.Margin = new Padding(0, 0, 1, 1);
        lblDenomination1000.Name = "lblDenomination1000";
        lblDenomination1000.Size = new Size(231, 35);
        lblDenomination1000.TabIndex = 27;
        lblDenomination1000.Text = "1.000 đ";
        lblDenomination1000.TextAlign = ContentAlignment.MiddleCenter;
        lblDenomination1000.UseMnemonic = false;
        // 
        // layoutBills1000
        // 
        layoutBills1000.BackColor = Color.White;
        layoutBills1000.ColumnCount = 1;
        layoutBills1000.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutBills1000.Controls.Add(txtBills1000, 0, 0);
        layoutBills1000.Dock = DockStyle.Fill;
        layoutBills1000.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutBills1000.Location = new Point(232, 322);
        layoutBills1000.Margin = new Padding(0, 0, 1, 1);
        layoutBills1000.Name = "layoutBills1000";
        layoutBills1000.RowCount = 1;
        layoutBills1000.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutBills1000.Size = new Size(160, 35);
        layoutBills1000.TabIndex = 28;
        // 
        // txtBills1000
        // 
        txtBills1000.AccessibleName = "Số tờ 1.000 đ";
        txtBills1000.Anchor = AnchorStyles.None;
        txtBills1000.BackColor = Color.White;
        txtBills1000.BorderStyle = BorderStyle.FixedSingle;
        txtBills1000.Font = new Font("Segoe UI", 9F);
        txtBills1000.Location = new Point(38, 4);
        txtBills1000.Margin = new Padding(0);
        txtBills1000.Name = "txtBills1000";
        txtBills1000.ReadOnly = true;
        txtBills1000.Size = new Size(84, 27);
        txtBills1000.TabIndex = 0;
        txtBills1000.TabStop = false;
        txtBills1000.Text = "2";
        txtBills1000.TextAlign = HorizontalAlignment.Center;
        // 
        // lblAmount1000
        // 
        lblAmount1000.BackColor = Color.White;
        lblAmount1000.Dock = DockStyle.Fill;
        lblAmount1000.Location = new Point(393, 322);
        lblAmount1000.Margin = new Padding(0, 0, 0, 1);
        lblAmount1000.Name = "lblAmount1000";
        lblAmount1000.Padding = new Padding(0, 0, 14, 0);
        lblAmount1000.Size = new Size(253, 35);
        lblAmount1000.TabIndex = 29;
        lblAmount1000.Text = "2.000 đ";
        lblAmount1000.TextAlign = ContentAlignment.MiddleRight;
        lblAmount1000.UseMnemonic = false;
        // 
        // layoutCountedCash
        // 
        layoutCountedCash.BackColor = Color.FromArgb(241, 245, 249);
        layoutCountedCash.ColumnCount = 2;
        layoutDenominations.SetColumnSpan(layoutCountedCash, 3);
        layoutCountedCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        layoutCountedCash.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        layoutCountedCash.Controls.Add(lblCountedCashCaption, 0, 0);
        layoutCountedCash.Controls.Add(lblCountedCashValue, 1, 0);
        layoutCountedCash.Dock = DockStyle.Fill;
        layoutCountedCash.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutCountedCash.Location = new Point(0, 358);
        layoutCountedCash.Margin = new Padding(0);
        layoutCountedCash.Name = "layoutCountedCash";
        layoutCountedCash.Padding = new Padding(14, 0, 14, 0);
        layoutCountedCash.RowCount = 1;
        layoutCountedCash.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutCountedCash.Size = new Size(646, 42);
        layoutCountedCash.TabIndex = 30;
        // 
        // lblCountedCashCaption
        // 
        lblCountedCashCaption.Dock = DockStyle.Fill;
        lblCountedCashCaption.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblCountedCashCaption.Location = new Point(14, 0);
        lblCountedCashCaption.Margin = new Padding(0);
        lblCountedCashCaption.Name = "lblCountedCashCaption";
        lblCountedCashCaption.Size = new Size(358, 42);
        lblCountedCashCaption.TabIndex = 0;
        lblCountedCashCaption.Text = "Tiền mặt thực đếm";
        lblCountedCashCaption.TextAlign = ContentAlignment.MiddleLeft;
        lblCountedCashCaption.UseMnemonic = false;
        // 
        // lblCountedCashValue
        // 
        lblCountedCashValue.Dock = DockStyle.Fill;
        lblCountedCashValue.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblCountedCashValue.Location = new Point(372, 0);
        lblCountedCashValue.Margin = new Padding(0);
        lblCountedCashValue.Name = "lblCountedCashValue";
        lblCountedCashValue.Size = new Size(260, 42);
        lblCountedCashValue.TabIndex = 1;
        lblCountedCashValue.Text = "10.320.000 đ";
        lblCountedCashValue.TextAlign = ContentAlignment.MiddleRight;
        lblCountedCashValue.UseMnemonic = false;
        // 
        // lblVariance
        // 
        lblVariance.Anchor = AnchorStyles.Right;
        lblVariance.BackColor = Color.FromArgb(220, 252, 231);
        lblVariance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblVariance.ForeColor = Color.FromArgb(22, 101, 52);
        lblVariance.Location = new Point(380, 460);
        lblVariance.Margin = new Padding(0);
        lblVariance.Name = "lblVariance";
        lblVariance.Size = new Size(280, 32);
        lblVariance.TabIndex = 2;
        lblVariance.Text = "✓  Chênh lệch 0 đ · Khớp quỹ";
        lblVariance.TextAlign = ContentAlignment.MiddleCenter;
        lblVariance.UseMnemonic = false;
        // 
        // layoutHandoverNote
        // 
        layoutHandoverNote.ColumnCount = 2;
        layoutHandoverNote.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146F));
        layoutHandoverNote.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutHandoverNote.Controls.Add(lblHandoverNote, 0, 0);
        layoutHandoverNote.Controls.Add(txtHandoverNote, 1, 0);
        layoutHandoverNote.Dock = DockStyle.Fill;
        layoutHandoverNote.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutHandoverNote.Location = new Point(18, 500);
        layoutHandoverNote.Margin = new Padding(6, 0, 0, 0);
        layoutHandoverNote.Name = "layoutHandoverNote";
        layoutHandoverNote.RowCount = 1;
        layoutHandoverNote.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutHandoverNote.Size = new Size(642, 43);
        layoutHandoverNote.TabIndex = 3;
        // 
        // lblHandoverNote
        // 
        lblHandoverNote.Dock = DockStyle.Fill;
        lblHandoverNote.Location = new Point(0, 0);
        lblHandoverNote.Margin = new Padding(0);
        lblHandoverNote.Name = "lblHandoverNote";
        lblHandoverNote.Size = new Size(146, 43);
        lblHandoverNote.TabIndex = 0;
        lblHandoverNote.Text = "Ghi chú bàn giao";
        lblHandoverNote.TextAlign = ContentAlignment.MiddleLeft;
        lblHandoverNote.UseMnemonic = false;
        // 
        // txtHandoverNote
        // 
        txtHandoverNote.AccessibleName = "Ghi chú bàn giao";
        txtHandoverNote.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        txtHandoverNote.BackColor = Color.White;
        txtHandoverNote.BorderStyle = BorderStyle.FixedSingle;
        txtHandoverNote.Location = new Point(146, 6);
        txtHandoverNote.Margin = new Padding(0);
        txtHandoverNote.Name = "txtHandoverNote";
        txtHandoverNote.PlaceholderText = "Không bắt buộc khi khớp quỹ";
        txtHandoverNote.Size = new Size(496, 30);
        txtHandoverNote.TabIndex = 1;
        // 
        // pnlFooter
        // 
        pnlFooter.BackColor = Color.FromArgb(226, 232, 240);
        pnlFooter.Controls.Add(layoutFooter);
        pnlFooter.Dock = DockStyle.Fill;
        pnlFooter.Location = new Point(0, 661);
        pnlFooter.Margin = new Padding(0);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Padding = new Padding(0, 1, 0, 0);
        pnlFooter.Size = new Size(1136, 69);
        pnlFooter.TabIndex = 2;
        // 
        // layoutFooter
        // 
        layoutFooter.BackColor = Color.White;
        layoutFooter.ColumnCount = 3;
        layoutFooter.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 214F));
        layoutFooter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layoutFooter.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178F));
        layoutFooter.Controls.Add(btnBackToOverview, 0, 0);
        layoutFooter.Controls.Add(btnSubmitHandover, 2, 0);
        layoutFooter.Dock = DockStyle.Fill;
        layoutFooter.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        layoutFooter.Location = new Point(0, 1);
        layoutFooter.Margin = new Padding(0);
        layoutFooter.Name = "layoutFooter";
        layoutFooter.Padding = new Padding(16, 12, 16, 12);
        layoutFooter.RowCount = 1;
        layoutFooter.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layoutFooter.Size = new Size(1136, 68);
        layoutFooter.TabIndex = 0;
        // 
        // btnBackToOverview
        // 
        btnBackToOverview.BackColor = Color.White;
        btnBackToOverview.Dock = DockStyle.Fill;
        btnBackToOverview.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        btnBackToOverview.FlatStyle = FlatStyle.Flat;
        btnBackToOverview.Font = new Font("Segoe UI", 10F);
        btnBackToOverview.ForeColor = Color.FromArgb(15, 23, 42);
        btnBackToOverview.Location = new Point(16, 12);
        btnBackToOverview.Margin = new Padding(0);
        btnBackToOverview.Name = "btnBackToOverview";
        btnBackToOverview.Size = new Size(214, 44);
        btnBackToOverview.TabIndex = 0;
        btnBackToOverview.Text = "‹  Quay lại tổng quan";
        btnBackToOverview.UseMnemonic = false;
        btnBackToOverview.UseVisualStyleBackColor = false;
        btnBackToOverview.Click += BtnBackToOverview_Click;
        // 
        // btnSubmitHandover
        // 
        btnSubmitHandover.BackColor = Color.FromArgb(37, 99, 235);
        btnSubmitHandover.Dock = DockStyle.Fill;
        btnSubmitHandover.FlatAppearance.BorderSize = 0;
        btnSubmitHandover.FlatStyle = FlatStyle.Flat;
        btnSubmitHandover.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnSubmitHandover.ForeColor = Color.White;
        btnSubmitHandover.Location = new Point(942, 12);
        btnSubmitHandover.Margin = new Padding(0);
        btnSubmitHandover.Name = "btnSubmitHandover";
        btnSubmitHandover.Size = new Size(178, 44);
        btnSubmitHandover.TabIndex = 1;
        btnSubmitHandover.Text = "Gửi bàn giao";
        btnSubmitHandover.UseMnemonic = false;
        btnSubmitHandover.UseVisualStyleBackColor = false;
        // 
        // ShiftHandoverView
        // 
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(241, 245, 249);
        Controls.Add(pnlViewport);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(15, 23, 42);
        Name = "ShiftHandoverView";
        Size = new Size(1136, 730);
        pnlViewport.ResumeLayout(false);
        layoutPage.ResumeLayout(false);
        layoutHeading.ResumeLayout(false);
        layoutCards.ResumeLayout(false);
        pnlSystemCash.ResumeLayout(false);
        layoutSystemCash.ResumeLayout(false);
        layoutExpectedCash.ResumeLayout(false);
        pnlCashCount.ResumeLayout(false);
        layoutCashCount.ResumeLayout(false);
        pnlDenominations.ResumeLayout(false);
        layoutDenominations.ResumeLayout(false);
        layoutBills500000.ResumeLayout(false);
        layoutBills500000.PerformLayout();
        layoutBills200000.ResumeLayout(false);
        layoutBills200000.PerformLayout();
        layoutBills100000.ResumeLayout(false);
        layoutBills100000.PerformLayout();
        layoutBills50000.ResumeLayout(false);
        layoutBills50000.PerformLayout();
        layoutBills20000.ResumeLayout(false);
        layoutBills20000.PerformLayout();
        layoutBills10000.ResumeLayout(false);
        layoutBills10000.PerformLayout();
        layoutBills5000.ResumeLayout(false);
        layoutBills5000.PerformLayout();
        layoutBills2000.ResumeLayout(false);
        layoutBills2000.PerformLayout();
        layoutBills1000.ResumeLayout(false);
        layoutBills1000.PerformLayout();
        layoutCountedCash.ResumeLayout(false);
        layoutHandoverNote.ResumeLayout(false);
        layoutHandoverNote.PerformLayout();
        pnlFooter.ResumeLayout(false);
        layoutFooter.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel pnlViewport;
    private TableLayoutPanel layoutPage;
    private TableLayoutPanel layoutHeading;
    private Label lblTitle;
    private Label lblShiftDetails;
    private TableLayoutPanel layoutCards;
    private Panel pnlSystemCash;
    private TableLayoutPanel layoutSystemCash;
    private Label lblSystemCashTitle;
    private Panel pnlSystemTitleDivider;
    private Label lblOpeningCashCaption;
    private Label lblOpeningCashValue;
    private Panel pnlOpeningCashDivider;
    private Label lblCashReceivedCaption;
    private Label lblCashReceivedValue;
    private Panel pnlCashReceivedDivider;
    private Label lblCashRefundCaption;
    private Label lblCashRefundValue;
    private Panel pnlCashRefundDivider;
    private TableLayoutPanel layoutExpectedCash;
    private Label lblExpectedCashCaption;
    private Label lblExpectedCashValue;
    private Panel pnlCashCount;
    private TableLayoutPanel layoutCashCount;
    private Label lblCashCountTitle;
    private Panel pnlDenominations;
    private TableLayoutPanel layoutDenominations;
    private Label lblDenominationHeader;
    private Label lblBillCountHeader;
    private Label lblAmountHeader;
    private Label lblDenomination500000;
    private TableLayoutPanel layoutBills500000;
    private TextBox txtBills500000;
    private Label lblAmount500000;
    private Label lblDenomination200000;
    private TableLayoutPanel layoutBills200000;
    private TextBox txtBills200000;
    private Label lblAmount200000;
    private Label lblDenomination100000;
    private TableLayoutPanel layoutBills100000;
    private TextBox txtBills100000;
    private Label lblAmount100000;
    private Label lblDenomination50000;
    private TableLayoutPanel layoutBills50000;
    private TextBox txtBills50000;
    private Label lblAmount50000;
    private Label lblDenomination20000;
    private TableLayoutPanel layoutBills20000;
    private TextBox txtBills20000;
    private Label lblAmount20000;
    private Label lblDenomination10000;
    private TableLayoutPanel layoutBills10000;
    private TextBox txtBills10000;
    private Label lblAmount10000;
    private Label lblDenomination5000;
    private TableLayoutPanel layoutBills5000;
    private TextBox txtBills5000;
    private Label lblAmount5000;
    private Label lblDenomination2000;
    private TableLayoutPanel layoutBills2000;
    private TextBox txtBills2000;
    private Label lblAmount2000;
    private Label lblDenomination1000;
    private TableLayoutPanel layoutBills1000;
    private TextBox txtBills1000;
    private Label lblAmount1000;
    private TableLayoutPanel layoutCountedCash;
    private Label lblCountedCashCaption;
    private Label lblCountedCashValue;
    private Label lblVariance;
    private TableLayoutPanel layoutHandoverNote;
    private Label lblHandoverNote;
    private TextBox txtHandoverNote;
    private Panel pnlFooter;
    private TableLayoutPanel layoutFooter;
    private Button btnBackToOverview;
    private Button btnSubmitHandover;
}
