namespace Cinema.WinForms.Features.Administration;

partial class CinemaPolicyView
{
    /// <summary>
    /// Biến cần cho Designer.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Giải phóng các tài nguyên đang dùng.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Bố cục màn hình. Hãy sửa bằng cửa sổ Design, không sửa tay phần này.
    /// </summary>
    private void InitializeComponent()
    {
        leftPanel = new Panel();
        timingCard = new Panel();
        lblTimingCard = new Label();
        timingFields = new TableLayoutPanel();
        lblSeatHold = new Label();
        rowSeatHold = new FlowLayoutPanel();
        seatHold = new NumericUpDown();
        hintSeatHold = new Label();
        lblSalesCutoff = new Label();
        rowSalesCutoff = new FlowLayoutPanel();
        salesCutoff = new NumericUpDown();
        hintSalesCutoff = new Label();
        lblGateOpens = new Label();
        rowGateOpens = new FlowLayoutPanel();
        gateOpens = new NumericUpDown();
        hintGateOpens = new Label();
        lblCloseGateEarly = new Label();
        closeGateEarly = new CheckBox();
        lblGateCloses = new Label();
        rowGateCloses = new FlowLayoutPanel();
        gateCloses = new NumericUpDown();
        hintGateCloses = new Label();
        cardGap = new Panel();
        refundCard = new Panel();
        lblRefundCard = new Label();
        refundFields = new TableLayoutPanel();
        lblRefundCutoff = new Label();
        rowRefundCutoff = new FlowLayoutPanel();
        refundCutoff = new NumericUpDown();
        hintRefundCutoff = new Label();
        lblRefundFee = new Label();
        rowRefundFee = new FlowLayoutPanel();
        refundFee = new NumericUpDown();
        hintRefundFee = new Label();
        splitter = new Splitter();
        summaryCard = new Panel();
        lblSummaryCard = new Label();
        summary = new Label();
        save = new Button();
        Body.SuspendLayout();
        leftPanel.SuspendLayout();
        timingCard.SuspendLayout();
        timingFields.SuspendLayout();
        rowSeatHold.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)seatHold).BeginInit();
        rowSalesCutoff.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)salesCutoff).BeginInit();
        rowGateOpens.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gateOpens).BeginInit();
        rowGateCloses.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gateCloses).BeginInit();
        refundCard.SuspendLayout();
        refundFields.SuspendLayout();
        rowRefundCutoff.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)refundCutoff).BeginInit();
        rowRefundFee.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)refundFee).BeginInit();
        summaryCard.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(leftPanel);
        Body.Controls.Add(splitter);
        Body.Controls.Add(summaryCard);
        Body.Size = new Size(1395, 587);
        // 
        // leftPanel
        // 
        leftPanel.BackColor = Color.FromArgb(241, 245, 249);
        leftPanel.Controls.Add(timingCard);
        leftPanel.Controls.Add(cardGap);
        leftPanel.Controls.Add(refundCard);
        leftPanel.Dock = DockStyle.Fill;
        leftPanel.Location = new Point(0, 0);
        leftPanel.Name = "leftPanel";
        leftPanel.Size = new Size(1043, 587);
        leftPanel.TabIndex = 0;
        // 
        // timingCard
        // 
        timingCard.BackColor = Color.White;
        timingCard.Controls.Add(lblTimingCard);
        timingCard.Controls.Add(timingFields);
        timingCard.Dock = DockStyle.Top;
        timingCard.Location = new Point(0, 166);
        timingCard.Name = "timingCard";
        timingCard.Padding = new Padding(18, 50, 18, 16);
        timingCard.Size = new Size(1043, 275);
        timingCard.TabIndex = 0;
        // 
        // lblTimingCard
        // 
        lblTimingCard.AutoSize = true;
        lblTimingCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblTimingCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblTimingCard.Location = new Point(18, 18);
        lblTimingCard.Name = "lblTimingCard";
        lblTimingCard.Size = new Size(174, 23);
        lblTimingCard.TabIndex = 0;
        lblTimingCard.Text = "QUY ĐỊNH GIỜ GIẤC";
        lblTimingCard.UseMnemonic = false;
        // 
        // timingFields
        // 
        timingFields.AutoSize = true;
        timingFields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        timingFields.BackColor = Color.Transparent;
        timingFields.ColumnCount = 2;
        timingFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        timingFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        timingFields.Controls.Add(lblSeatHold, 0, 0);
        timingFields.Controls.Add(rowSeatHold, 1, 0);
        timingFields.Controls.Add(lblSalesCutoff, 0, 1);
        timingFields.Controls.Add(rowSalesCutoff, 1, 1);
        timingFields.Controls.Add(lblGateOpens, 0, 2);
        timingFields.Controls.Add(rowGateOpens, 1, 2);
        timingFields.Controls.Add(lblCloseGateEarly, 0, 3);
        timingFields.Controls.Add(closeGateEarly, 1, 3);
        timingFields.Controls.Add(lblGateCloses, 0, 4);
        timingFields.Controls.Add(rowGateCloses, 1, 4);
        timingFields.Dock = DockStyle.Top;
        timingFields.Location = new Point(18, 50);
        timingFields.Name = "timingFields";
        timingFields.RowCount = 5;
        timingFields.RowStyles.Add(new RowStyle());
        timingFields.RowStyles.Add(new RowStyle());
        timingFields.RowStyles.Add(new RowStyle());
        timingFields.RowStyles.Add(new RowStyle());
        timingFields.RowStyles.Add(new RowStyle());
        timingFields.Size = new Size(1007, 191);
        timingFields.TabIndex = 1;
        // 
        // lblSeatHold
        // 
        lblSeatHold.AutoSize = true;
        lblSeatHold.Font = new Font("Segoe UI", 9.5F);
        lblSeatHold.ForeColor = Color.FromArgb(15, 23, 42);
        lblSeatHold.Location = new Point(0, 10);
        lblSeatHold.Margin = new Padding(0, 10, 12, 4);
        lblSeatHold.Name = "lblSeatHold";
        lblSeatHold.Size = new Size(168, 21);
        lblSeatHold.TabIndex = 0;
        lblSeatHold.Text = "Giữ ghế khi thanh toán";
        lblSeatHold.UseMnemonic = false;
        // 
        // rowSeatHold
        // 
        rowSeatHold.AutoSize = true;
        rowSeatHold.BackColor = Color.Transparent;
        rowSeatHold.Controls.Add(seatHold);
        rowSeatHold.Controls.Add(hintSeatHold);
        rowSeatHold.Location = new Point(260, 0);
        rowSeatHold.Margin = new Padding(0);
        rowSeatHold.Name = "rowSeatHold";
        rowSeatHold.Size = new Size(187, 39);
        rowSeatHold.TabIndex = 1;
        rowSeatHold.WrapContents = false;
        // 
        // seatHold
        // 
        seatHold.Font = new Font("Segoe UI", 9.5F);
        seatHold.Location = new Point(0, 6);
        seatHold.Margin = new Padding(0, 6, 0, 4);
        seatHold.Maximum = new decimal(new int[] { 120, 0, 0, 0 });
        seatHold.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        seatHold.Name = "seatHold";
        seatHold.Size = new Size(140, 29);
        seatHold.TabIndex = 0;
        seatHold.TextAlign = HorizontalAlignment.Right;
        seatHold.ThousandsSeparator = true;
        seatHold.Value = new decimal(new int[] { 1, 0, 0, 0 });
        // 
        // hintSeatHold
        // 
        hintSeatHold.AutoSize = true;
        hintSeatHold.Font = new Font("Segoe UI", 8.5F);
        hintSeatHold.ForeColor = Color.FromArgb(100, 116, 139);
        hintSeatHold.Location = new Point(148, 10);
        hintSeatHold.Margin = new Padding(8, 10, 0, 0);
        hintSeatHold.Name = "hintSeatHold";
        hintSeatHold.Size = new Size(39, 20);
        hintSeatHold.TabIndex = 1;
        hintSeatHold.Text = "phút";
        // 
        // lblSalesCutoff
        // 
        lblSalesCutoff.AutoSize = true;
        lblSalesCutoff.Font = new Font("Segoe UI", 9.5F);
        lblSalesCutoff.ForeColor = Color.FromArgb(15, 23, 42);
        lblSalesCutoff.Location = new Point(0, 49);
        lblSalesCutoff.Margin = new Padding(0, 10, 12, 4);
        lblSalesCutoff.Name = "lblSalesCutoff";
        lblSalesCutoff.Size = new Size(217, 21);
        lblSalesCutoff.TabIndex = 2;
        lblSalesCutoff.Text = "Ngừng bán vé trước giờ chiếu";
        lblSalesCutoff.UseMnemonic = false;
        // 
        // rowSalesCutoff
        // 
        rowSalesCutoff.AutoSize = true;
        rowSalesCutoff.BackColor = Color.Transparent;
        rowSalesCutoff.Controls.Add(salesCutoff);
        rowSalesCutoff.Controls.Add(hintSalesCutoff);
        rowSalesCutoff.Location = new Point(260, 39);
        rowSalesCutoff.Margin = new Padding(0);
        rowSalesCutoff.Name = "rowSalesCutoff";
        rowSalesCutoff.Size = new Size(187, 39);
        rowSalesCutoff.TabIndex = 3;
        rowSalesCutoff.WrapContents = false;
        // 
        // salesCutoff
        // 
        salesCutoff.Font = new Font("Segoe UI", 9.5F);
        salesCutoff.Location = new Point(0, 6);
        salesCutoff.Margin = new Padding(0, 6, 0, 4);
        salesCutoff.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        salesCutoff.Name = "salesCutoff";
        salesCutoff.Size = new Size(140, 29);
        salesCutoff.TabIndex = 0;
        salesCutoff.TextAlign = HorizontalAlignment.Right;
        salesCutoff.ThousandsSeparator = true;
        // 
        // hintSalesCutoff
        // 
        hintSalesCutoff.AutoSize = true;
        hintSalesCutoff.Font = new Font("Segoe UI", 8.5F);
        hintSalesCutoff.ForeColor = Color.FromArgb(100, 116, 139);
        hintSalesCutoff.Location = new Point(148, 10);
        hintSalesCutoff.Margin = new Padding(8, 10, 0, 0);
        hintSalesCutoff.Name = "hintSalesCutoff";
        hintSalesCutoff.Size = new Size(39, 20);
        hintSalesCutoff.TabIndex = 1;
        hintSalesCutoff.Text = "phút";
        // 
        // lblGateOpens
        // 
        lblGateOpens.AutoSize = true;
        lblGateOpens.Font = new Font("Segoe UI", 9.5F);
        lblGateOpens.ForeColor = Color.FromArgb(15, 23, 42);
        lblGateOpens.Location = new Point(0, 88);
        lblGateOpens.Margin = new Padding(0, 10, 12, 4);
        lblGateOpens.Name = "lblGateOpens";
        lblGateOpens.Size = new Size(194, 21);
        lblGateOpens.TabIndex = 4;
        lblGateOpens.Text = "Mở soát vé (check-in) sớm";
        lblGateOpens.UseMnemonic = false;
        // 
        // rowGateOpens
        // 
        rowGateOpens.AutoSize = true;
        rowGateOpens.BackColor = Color.Transparent;
        rowGateOpens.Controls.Add(gateOpens);
        rowGateOpens.Controls.Add(hintGateOpens);
        rowGateOpens.Location = new Point(260, 78);
        rowGateOpens.Margin = new Padding(0);
        rowGateOpens.Name = "rowGateOpens";
        rowGateOpens.Size = new Size(291, 39);
        rowGateOpens.TabIndex = 5;
        rowGateOpens.WrapContents = false;
        // 
        // gateOpens
        // 
        gateOpens.Font = new Font("Segoe UI", 9.5F);
        gateOpens.Location = new Point(0, 6);
        gateOpens.Margin = new Padding(0, 6, 0, 4);
        gateOpens.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        gateOpens.Name = "gateOpens";
        gateOpens.Size = new Size(140, 29);
        gateOpens.TabIndex = 0;
        gateOpens.TextAlign = HorizontalAlignment.Right;
        gateOpens.ThousandsSeparator = true;
        // 
        // hintGateOpens
        // 
        hintGateOpens.AutoSize = true;
        hintGateOpens.Font = new Font("Segoe UI", 8.5F);
        hintGateOpens.ForeColor = Color.FromArgb(100, 116, 139);
        hintGateOpens.Location = new Point(148, 10);
        hintGateOpens.Margin = new Padding(8, 10, 0, 0);
        hintGateOpens.Name = "hintGateOpens";
        hintGateOpens.Size = new Size(143, 20);
        hintGateOpens.TabIndex = 1;
        hintGateOpens.Text = "phút trước giờ chiếu";
        // 
        // lblCloseGateEarly
        // 
        lblCloseGateEarly.AutoSize = true;
        lblCloseGateEarly.Font = new Font("Segoe UI", 9.5F);
        lblCloseGateEarly.ForeColor = Color.FromArgb(15, 23, 42);
        lblCloseGateEarly.Location = new Point(0, 127);
        lblCloseGateEarly.Margin = new Padding(0, 10, 12, 4);
        lblCloseGateEarly.Name = "lblCloseGateEarly";
        lblCloseGateEarly.Size = new Size(121, 21);
        lblCloseGateEarly.TabIndex = 6;
        lblCloseGateEarly.Text = "Đóng cổng sớm";
        lblCloseGateEarly.UseMnemonic = false;
        // 
        // closeGateEarly
        // 
        closeGateEarly.AutoSize = true;
        closeGateEarly.Font = new Font("Segoe UI", 9.5F);
        closeGateEarly.Location = new Point(260, 123);
        closeGateEarly.Margin = new Padding(0, 6, 0, 4);
        closeGateEarly.Name = "closeGateEarly";
        closeGateEarly.Size = new Size(202, 25);
        closeGateEarly.TabIndex = 7;
        closeGateEarly.Text = "Dùng giới hạn theo phút";
        // 
        // lblGateCloses
        // 
        lblGateCloses.AutoSize = true;
        lblGateCloses.Font = new Font("Segoe UI", 9.5F);
        lblGateCloses.ForeColor = Color.FromArgb(15, 23, 42);
        lblGateCloses.Location = new Point(0, 162);
        lblGateCloses.Margin = new Padding(0, 10, 12, 4);
        lblGateCloses.Name = "lblGateCloses";
        lblGateCloses.Size = new Size(125, 21);
        lblGateCloses.TabIndex = 8;
        lblGateCloses.Text = "Giới hạn vào rạp";
        lblGateCloses.UseMnemonic = false;
        // 
        // rowGateCloses
        // 
        rowGateCloses.AutoSize = true;
        rowGateCloses.BackColor = Color.Transparent;
        rowGateCloses.Controls.Add(gateCloses);
        rowGateCloses.Controls.Add(hintGateCloses);
        rowGateCloses.Location = new Point(260, 152);
        rowGateCloses.Margin = new Padding(0);
        rowGateCloses.Name = "rowGateCloses";
        rowGateCloses.Size = new Size(329, 39);
        rowGateCloses.TabIndex = 9;
        rowGateCloses.WrapContents = false;
        // 
        // gateCloses
        // 
        gateCloses.Font = new Font("Segoe UI", 9.5F);
        gateCloses.Location = new Point(0, 6);
        gateCloses.Margin = new Padding(0, 6, 0, 4);
        gateCloses.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        gateCloses.Name = "gateCloses";
        gateCloses.Size = new Size(140, 29);
        gateCloses.TabIndex = 0;
        gateCloses.TextAlign = HorizontalAlignment.Right;
        gateCloses.ThousandsSeparator = true;
        // 
        // hintGateCloses
        // 
        hintGateCloses.AutoSize = true;
        hintGateCloses.Font = new Font("Segoe UI", 8.5F);
        hintGateCloses.ForeColor = Color.FromArgb(100, 116, 139);
        hintGateCloses.Location = new Point(148, 10);
        hintGateCloses.Margin = new Padding(8, 10, 0, 0);
        hintGateCloses.Name = "hintGateCloses";
        hintGateCloses.Size = new Size(181, 20);
        hintGateCloses.TabIndex = 1;
        hintGateCloses.Text = "phút sau khi phim bắt đầu";
        // 
        // cardGap
        // 
        cardGap.BackColor = Color.Transparent;
        cardGap.Dock = DockStyle.Top;
        cardGap.Location = new Point(0, 150);
        cardGap.Name = "cardGap";
        cardGap.Size = new Size(1043, 16);
        cardGap.TabIndex = 1;
        // 
        // refundCard
        // 
        refundCard.BackColor = Color.White;
        refundCard.Controls.Add(lblRefundCard);
        refundCard.Controls.Add(refundFields);
        refundCard.Dock = DockStyle.Top;
        refundCard.Location = new Point(0, 0);
        refundCard.Name = "refundCard";
        refundCard.Padding = new Padding(18, 50, 18, 16);
        refundCard.Size = new Size(1043, 150);
        refundCard.TabIndex = 2;
        // 
        // lblRefundCard
        // 
        lblRefundCard.AutoSize = true;
        lblRefundCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblRefundCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblRefundCard.Location = new Point(18, 18);
        lblRefundCard.Name = "lblRefundCard";
        lblRefundCard.Size = new Size(124, 23);
        lblRefundCard.TabIndex = 0;
        lblRefundCard.Text = "HOÀN TRẢ VÉ";
        lblRefundCard.UseMnemonic = false;
        // 
        // refundFields
        // 
        refundFields.AutoSize = true;
        refundFields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        refundFields.BackColor = Color.Transparent;
        refundFields.ColumnCount = 2;
        refundFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        refundFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        refundFields.Controls.Add(lblRefundCutoff, 0, 0);
        refundFields.Controls.Add(rowRefundCutoff, 1, 0);
        refundFields.Controls.Add(lblRefundFee, 0, 1);
        refundFields.Controls.Add(rowRefundFee, 1, 1);
        refundFields.Dock = DockStyle.Top;
        refundFields.Location = new Point(18, 50);
        refundFields.Name = "refundFields";
        refundFields.RowCount = 2;
        refundFields.RowStyles.Add(new RowStyle());
        refundFields.RowStyles.Add(new RowStyle());
        refundFields.Size = new Size(1007, 78);
        refundFields.TabIndex = 1;
        // 
        // lblRefundCutoff
        // 
        lblRefundCutoff.AutoSize = true;
        lblRefundCutoff.Font = new Font("Segoe UI", 9.5F);
        lblRefundCutoff.ForeColor = Color.FromArgb(15, 23, 42);
        lblRefundCutoff.Location = new Point(0, 10);
        lblRefundCutoff.Margin = new Padding(0, 10, 12, 4);
        lblRefundCutoff.Name = "lblRefundCutoff";
        lblRefundCutoff.Size = new Size(195, 21);
        lblRefundCutoff.TabIndex = 0;
        lblRefundCutoff.Text = "Được hoàn trước giờ chiếu";
        lblRefundCutoff.UseMnemonic = false;
        // 
        // rowRefundCutoff
        // 
        rowRefundCutoff.AutoSize = true;
        rowRefundCutoff.BackColor = Color.Transparent;
        rowRefundCutoff.Controls.Add(refundCutoff);
        rowRefundCutoff.Controls.Add(hintRefundCutoff);
        rowRefundCutoff.Location = new Point(260, 0);
        rowRefundCutoff.Margin = new Padding(0);
        rowRefundCutoff.Name = "rowRefundCutoff";
        rowRefundCutoff.Size = new Size(187, 39);
        rowRefundCutoff.TabIndex = 1;
        rowRefundCutoff.WrapContents = false;
        // 
        // refundCutoff
        // 
        refundCutoff.Font = new Font("Segoe UI", 9.5F);
        refundCutoff.Location = new Point(0, 6);
        refundCutoff.Margin = new Padding(0, 6, 0, 4);
        refundCutoff.Maximum = new decimal(new int[] { 10080, 0, 0, 0 });
        refundCutoff.Name = "refundCutoff";
        refundCutoff.Size = new Size(140, 29);
        refundCutoff.TabIndex = 0;
        refundCutoff.TextAlign = HorizontalAlignment.Right;
        refundCutoff.ThousandsSeparator = true;
        // 
        // hintRefundCutoff
        // 
        hintRefundCutoff.AutoSize = true;
        hintRefundCutoff.Font = new Font("Segoe UI", 8.5F);
        hintRefundCutoff.ForeColor = Color.FromArgb(100, 116, 139);
        hintRefundCutoff.Location = new Point(148, 10);
        hintRefundCutoff.Margin = new Padding(8, 10, 0, 0);
        hintRefundCutoff.Name = "hintRefundCutoff";
        hintRefundCutoff.Size = new Size(39, 20);
        hintRefundCutoff.TabIndex = 1;
        hintRefundCutoff.Text = "phút";
        // 
        // lblRefundFee
        // 
        lblRefundFee.AutoSize = true;
        lblRefundFee.Font = new Font("Segoe UI", 9.5F);
        lblRefundFee.ForeColor = Color.FromArgb(15, 23, 42);
        lblRefundFee.Location = new Point(0, 49);
        lblRefundFee.Margin = new Padding(0, 10, 12, 4);
        lblRefundFee.Name = "lblRefundFee";
        lblRefundFee.Size = new Size(146, 21);
        lblRefundFee.TabIndex = 2;
        lblRefundFee.Text = "Phí hoàn vé cố định";
        lblRefundFee.UseMnemonic = false;
        // 
        // rowRefundFee
        // 
        rowRefundFee.AutoSize = true;
        rowRefundFee.BackColor = Color.Transparent;
        rowRefundFee.Controls.Add(refundFee);
        rowRefundFee.Controls.Add(hintRefundFee);
        rowRefundFee.Location = new Point(260, 39);
        rowRefundFee.Margin = new Padding(0);
        rowRefundFee.Name = "rowRefundFee";
        rowRefundFee.Size = new Size(221, 39);
        rowRefundFee.TabIndex = 3;
        rowRefundFee.WrapContents = false;
        // 
        // refundFee
        // 
        refundFee.Font = new Font("Segoe UI", 9.5F);
        refundFee.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        refundFee.Location = new Point(0, 6);
        refundFee.Margin = new Padding(0, 6, 0, 4);
        refundFee.Maximum = new decimal(new int[] { 10000000, 0, 0, 0 });
        refundFee.Name = "refundFee";
        refundFee.Size = new Size(140, 29);
        refundFee.TabIndex = 0;
        refundFee.TextAlign = HorizontalAlignment.Right;
        refundFee.ThousandsSeparator = true;
        // 
        // hintRefundFee
        // 
        hintRefundFee.AutoSize = true;
        hintRefundFee.Font = new Font("Segoe UI", 8.5F);
        hintRefundFee.ForeColor = Color.FromArgb(100, 116, 139);
        hintRefundFee.Location = new Point(148, 10);
        hintRefundFee.Margin = new Padding(8, 10, 0, 0);
        hintRefundFee.Name = "hintRefundFee";
        hintRefundFee.Size = new Size(73, 20);
        hintRefundFee.TabIndex = 1;
        hintRefundFee.Text = "đồng / vé";
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(1043, 0);
        splitter.MinExtra = 360;
        splitter.MinSize = 300;
        splitter.Name = "splitter";
        splitter.Size = new Size(12, 587);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // summaryCard
        // 
        summaryCard.BackColor = Color.White;
        summaryCard.Controls.Add(lblSummaryCard);
        summaryCard.Controls.Add(summary);
        summaryCard.Controls.Add(save);
        summaryCard.Dock = DockStyle.Right;
        summaryCard.Location = new Point(1055, 0);
        summaryCard.Name = "summaryCard";
        summaryCard.Padding = new Padding(18, 50, 18, 16);
        summaryCard.Size = new Size(340, 587);
        summaryCard.TabIndex = 2;
        // 
        // lblSummaryCard
        // 
        lblSummaryCard.AutoSize = true;
        lblSummaryCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblSummaryCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblSummaryCard.Location = new Point(18, 18);
        lblSummaryCard.Name = "lblSummaryCard";
        lblSummaryCard.Size = new Size(301, 23);
        lblSummaryCard.TabIndex = 0;
        lblSummaryCard.Text = "CHÍNH SÁCH HIỂN THỊ CHO KHÁCH";
        lblSummaryCard.UseMnemonic = false;
        // 
        // summary
        // 
        summary.BackColor = Color.FromArgb(241, 245, 249);
        summary.Dock = DockStyle.Top;
        summary.Font = new Font("Consolas", 9F);
        summary.ForeColor = Color.FromArgb(15, 23, 42);
        summary.Location = new Point(18, 50);
        summary.Name = "summary";
        summary.Padding = new Padding(10);
        summary.Size = new Size(304, 150);
        summary.TabIndex = 1;
        summary.Text = "Vé được hoàn trước giờ chiếu 0 phút, miễn phí.\nGiữ ghế 1 phút khi thanh toán.\nNgừng bán vé 0 phút trước giờ chiếu.\nMở cổng 0 phút trước giờ chiếu.\nĐóng cổng khi suất chiếu kết thúc.";
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(22, 163, 74);
        save.Cursor = Cursors.Hand;
        save.Dock = DockStyle.Bottom;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(18, 529);
        save.Name = "save";
        save.Size = new Size(304, 42);
        save.TabIndex = 2;
        save.Text = "LƯU THAY ĐỔI (F2)";
        save.UseVisualStyleBackColor = false;
        // 
        // CinemaPolicyView
        // 
        Name = "CinemaPolicyView";
        PageTitle = "Chính sách rạp";
        Size = new Size(1395, 635);
        Body.ResumeLayout(false);
        leftPanel.ResumeLayout(false);
        timingCard.ResumeLayout(false);
        timingCard.PerformLayout();
        timingFields.ResumeLayout(false);
        timingFields.PerformLayout();
        rowSeatHold.ResumeLayout(false);
        rowSeatHold.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)seatHold).EndInit();
        rowSalesCutoff.ResumeLayout(false);
        rowSalesCutoff.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)salesCutoff).EndInit();
        rowGateOpens.ResumeLayout(false);
        rowGateOpens.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)gateOpens).EndInit();
        rowGateCloses.ResumeLayout(false);
        rowGateCloses.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)gateCloses).EndInit();
        refundCard.ResumeLayout(false);
        refundCard.PerformLayout();
        refundFields.ResumeLayout(false);
        refundFields.PerformLayout();
        rowRefundCutoff.ResumeLayout(false);
        rowRefundCutoff.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)refundCutoff).EndInit();
        rowRefundFee.ResumeLayout(false);
        rowRefundFee.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)refundFee).EndInit();
        summaryCard.ResumeLayout(false);
        summaryCard.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel leftPanel;
    private Splitter splitter;
    private Panel summaryCard;
    private Panel timingCard;
    private Panel cardGap;
    private Panel refundCard;
    private Label lblTimingCard;
    private TableLayoutPanel timingFields;
    private Label lblSeatHold;
    private FlowLayoutPanel rowSeatHold;
    private Label lblSalesCutoff;
    private FlowLayoutPanel rowSalesCutoff;
    private Label lblGateOpens;
    private FlowLayoutPanel rowGateOpens;
    private Label lblCloseGateEarly;
    private CheckBox closeGateEarly;
    private Label lblGateCloses;
    private FlowLayoutPanel rowGateCloses;
    private NumericUpDown seatHold;
    private Label hintSeatHold;
    private NumericUpDown salesCutoff;
    private Label hintSalesCutoff;
    private NumericUpDown gateOpens;
    private Label hintGateOpens;
    private NumericUpDown gateCloses;
    private Label hintGateCloses;
    private Label lblRefundCard;
    private TableLayoutPanel refundFields;
    private Label lblRefundCutoff;
    private FlowLayoutPanel rowRefundCutoff;
    private Label lblRefundFee;
    private FlowLayoutPanel rowRefundFee;
    private NumericUpDown refundCutoff;
    private Label hintRefundCutoff;
    private NumericUpDown refundFee;
    private Label hintRefundFee;
    private Label lblSummaryCard;
    private Label summary;
    private Button save;
}
