namespace Cinema.WinForms.Features.Administration;

partial class CinemaSettingsView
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
        hoursCard = new Panel();
        lblHoursCard = new Label();
        hourFields = new TableLayoutPanel();
        lblOpens = new Label();
        opens = new DateTimePicker();
        lblBoxCloses = new Label();
        rowBoxCloses = new FlowLayoutPanel();
        boxCloses = new FlowLayoutPanel();
        closes = new DateTimePicker();
        errHours = new Label();
        hintBoxCloses = new Label();
        cardGap = new Panel();
        infoCard = new Panel();
        lblInfoCard = new Label();
        infoFields = new TableLayoutPanel();
        lblCinemaName = new Label();
        rowCinemaName = new FlowLayoutPanel();
        cinemaName = new TextBox();
        errName = new Label();
        lblHotline = new Label();
        rowHotline = new FlowLayoutPanel();
        hotline = new TextBox();
        errHotline = new Label();
        lblAddress = new Label();
        rowAddress = new FlowLayoutPanel();
        address = new TextBox();
        errAddress = new Label();
        lblLogo = new Label();
        rowLogo = new FlowLayoutPanel();
        chooseLogo = new Button();
        logoFile = new Label();
        splitter = new Splitter();
        ticketCard = new Panel();
        lblTicketCard = new Label();
        preview = new Label();
        logoPreview = new PictureBox();
        save = new Button();
        Body.SuspendLayout();
        leftPanel.SuspendLayout();
        hoursCard.SuspendLayout();
        hourFields.SuspendLayout();
        rowBoxCloses.SuspendLayout();
        boxCloses.SuspendLayout();
        infoCard.SuspendLayout();
        infoFields.SuspendLayout();
        rowCinemaName.SuspendLayout();
        rowHotline.SuspendLayout();
        rowAddress.SuspendLayout();
        rowLogo.SuspendLayout();
        ticketCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)logoPreview).BeginInit();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(leftPanel);
        Body.Controls.Add(splitter);
        Body.Controls.Add(ticketCard);
        Body.Size = new Size(1232, 573);
        // 
        // leftPanel
        // 
        leftPanel.BackColor = Color.FromArgb(241, 245, 249);
        leftPanel.Controls.Add(hoursCard);
        leftPanel.Controls.Add(cardGap);
        leftPanel.Controls.Add(infoCard);
        leftPanel.Dock = DockStyle.Fill;
        leftPanel.Location = new Point(0, 0);
        leftPanel.Name = "leftPanel";
        leftPanel.Size = new Size(880, 573);
        leftPanel.TabIndex = 0;
        // 
        // hoursCard
        // 
        hoursCard.BackColor = Color.White;
        hoursCard.Controls.Add(lblHoursCard);
        hoursCard.Controls.Add(hourFields);
        hoursCard.Dock = DockStyle.Top;
        hoursCard.Location = new Point(0, 301);
        hoursCard.Name = "hoursCard";
        hoursCard.Padding = new Padding(18, 50, 18, 16);
        hoursCard.Size = new Size(880, 175);
        hoursCard.TabIndex = 0;
        // 
        // lblHoursCard
        // 
        lblHoursCard.AutoSize = true;
        lblHoursCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblHoursCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblHoursCard.Location = new Point(18, 18);
        lblHoursCard.Name = "lblHoursCard";
        lblHoursCard.Size = new Size(149, 23);
        lblHoursCard.TabIndex = 0;
        lblHoursCard.Text = "GIỜ HOẠT ĐỘNG";
        lblHoursCard.UseMnemonic = false;
        // 
        // hourFields
        // 
        hourFields.AutoSize = true;
        hourFields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        hourFields.BackColor = Color.Transparent;
        hourFields.ColumnCount = 2;
        hourFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        hourFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        hourFields.Controls.Add(lblOpens, 0, 0);
        hourFields.Controls.Add(opens, 1, 0);
        hourFields.Controls.Add(lblBoxCloses, 0, 1);
        hourFields.Controls.Add(rowBoxCloses, 1, 1);
        hourFields.Dock = DockStyle.Top;
        hourFields.Location = new Point(18, 50);
        hourFields.Name = "hourFields";
        hourFields.RowCount = 2;
        hourFields.RowStyles.Add(new RowStyle());
        hourFields.RowStyles.Add(new RowStyle());
        hourFields.Size = new Size(844, 104);
        hourFields.TabIndex = 1;
        // 
        // lblOpens
        // 
        lblOpens.AutoSize = true;
        lblOpens.Font = new Font("Segoe UI", 9.5F);
        lblOpens.ForeColor = Color.FromArgb(15, 23, 42);
        lblOpens.Location = new Point(0, 10);
        lblOpens.Margin = new Padding(0, 10, 12, 4);
        lblOpens.Name = "lblOpens";
        lblOpens.Size = new Size(62, 21);
        lblOpens.TabIndex = 0;
        lblOpens.Text = "Mở cửa";
        lblOpens.UseMnemonic = false;
        // 
        // opens
        // 
        opens.CustomFormat = "HH:mm";
        opens.Font = new Font("Segoe UI", 9.5F);
        opens.Format = DateTimePickerFormat.Custom;
        opens.Location = new Point(260, 6);
        opens.Margin = new Padding(0, 6, 0, 4);
        opens.Name = "opens";
        opens.ShowUpDown = true;
        opens.Size = new Size(140, 29);
        opens.TabIndex = 1;
        // 
        // lblBoxCloses
        // 
        lblBoxCloses.AutoSize = true;
        lblBoxCloses.Font = new Font("Segoe UI", 9.5F);
        lblBoxCloses.ForeColor = Color.FromArgb(15, 23, 42);
        lblBoxCloses.Location = new Point(0, 49);
        lblBoxCloses.Margin = new Padding(0, 10, 12, 4);
        lblBoxCloses.Name = "lblBoxCloses";
        lblBoxCloses.Size = new Size(76, 21);
        lblBoxCloses.TabIndex = 2;
        lblBoxCloses.Text = "Đóng cửa";
        lblBoxCloses.UseMnemonic = false;
        // 
        // rowBoxCloses
        // 
        rowBoxCloses.AutoSize = true;
        rowBoxCloses.BackColor = Color.Transparent;
        rowBoxCloses.Controls.Add(boxCloses);
        rowBoxCloses.Controls.Add(hintBoxCloses);
        rowBoxCloses.Location = new Point(260, 39);
        rowBoxCloses.Margin = new Padding(0);
        rowBoxCloses.Name = "rowBoxCloses";
        rowBoxCloses.Size = new Size(465, 65);
        rowBoxCloses.TabIndex = 3;
        rowBoxCloses.WrapContents = false;
        // 
        // boxCloses
        // 
        boxCloses.AutoSize = true;
        boxCloses.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        boxCloses.BackColor = Color.Transparent;
        boxCloses.Controls.Add(closes);
        boxCloses.Controls.Add(errHours);
        boxCloses.FlowDirection = FlowDirection.TopDown;
        boxCloses.Location = new Point(0, 6);
        boxCloses.Margin = new Padding(0, 6, 0, 4);
        boxCloses.Name = "boxCloses";
        boxCloses.Size = new Size(140, 55);
        boxCloses.TabIndex = 0;
        boxCloses.WrapContents = false;
        // 
        // closes
        // 
        closes.CustomFormat = "HH:mm";
        closes.Font = new Font("Segoe UI", 9.5F);
        closes.Format = DateTimePickerFormat.Custom;
        closes.Location = new Point(0, 0);
        closes.Margin = new Padding(0, 0, 0, 2);
        closes.Name = "closes";
        closes.ShowUpDown = true;
        closes.Size = new Size(140, 29);
        closes.TabIndex = 0;
        // 
        // errHours
        // 
        errHours.AutoSize = true;
        errHours.Font = new Font("Segoe UI", 8.5F);
        errHours.ForeColor = Color.FromArgb(220, 38, 38);
        errHours.Location = new Point(0, 31);
        errHours.Margin = new Padding(0, 0, 0, 4);
        errHours.Name = "errHours";
        errHours.Size = new Size(0, 20);
        errHours.TabIndex = 1;
        errHours.UseMnemonic = false;
        errHours.Visible = false;
        // 
        // hintBoxCloses
        // 
        hintBoxCloses.AutoSize = true;
        hintBoxCloses.Font = new Font("Segoe UI", 8.5F);
        hintBoxCloses.ForeColor = Color.FromArgb(100, 116, 139);
        hintBoxCloses.Location = new Point(148, 10);
        hintBoxCloses.Margin = new Padding(8, 10, 0, 0);
        hintBoxCloses.Name = "hintBoxCloses";
        hintBoxCloses.Size = new Size(317, 20);
        hintBoxCloses.TabIndex = 1;
        hintBoxCloses.Text = "(đóng sau 0:00 thì chọn giờ của ngày hôm sau)";
        // 
        // cardGap
        // 
        cardGap.BackColor = Color.Transparent;
        cardGap.Dock = DockStyle.Top;
        cardGap.Location = new Point(0, 285);
        cardGap.Name = "cardGap";
        cardGap.Size = new Size(880, 16);
        cardGap.TabIndex = 1;
        // 
        // infoCard
        // 
        infoCard.BackColor = Color.White;
        infoCard.Controls.Add(lblInfoCard);
        infoCard.Controls.Add(infoFields);
        infoCard.Dock = DockStyle.Top;
        infoCard.Location = new Point(0, 0);
        infoCard.Name = "infoCard";
        infoCard.Padding = new Padding(18, 50, 18, 16);
        infoCard.Size = new Size(880, 285);
        infoCard.TabIndex = 2;
        // 
        // lblInfoCard
        // 
        lblInfoCard.AutoSize = true;
        lblInfoCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblInfoCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblInfoCard.Location = new Point(18, 18);
        lblInfoCard.Name = "lblInfoCard";
        lblInfoCard.Size = new Size(142, 23);
        lblInfoCard.TabIndex = 0;
        lblInfoCard.Text = "THÔNG TIN RẠP";
        lblInfoCard.UseMnemonic = false;
        // 
        // infoFields
        // 
        infoFields.AutoSize = true;
        infoFields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        infoFields.BackColor = Color.Transparent;
        infoFields.ColumnCount = 2;
        infoFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        infoFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        infoFields.Controls.Add(lblCinemaName, 0, 0);
        infoFields.Controls.Add(rowCinemaName, 1, 0);
        infoFields.Controls.Add(lblHotline, 0, 1);
        infoFields.Controls.Add(rowHotline, 1, 1);
        infoFields.Controls.Add(lblAddress, 0, 2);
        infoFields.Controls.Add(rowAddress, 1, 2);
        infoFields.Controls.Add(lblLogo, 0, 3);
        infoFields.Controls.Add(rowLogo, 1, 3);
        infoFields.Dock = DockStyle.Top;
        infoFields.Location = new Point(18, 50);
        infoFields.Name = "infoFields";
        infoFields.RowCount = 4;
        infoFields.RowStyles.Add(new RowStyle());
        infoFields.RowStyles.Add(new RowStyle());
        infoFields.RowStyles.Add(new RowStyle());
        infoFields.RowStyles.Add(new RowStyle());
        infoFields.Size = new Size(844, 241);
        infoFields.TabIndex = 1;
        // 
        // lblCinemaName
        // 
        lblCinemaName.AutoSize = true;
        lblCinemaName.Font = new Font("Segoe UI", 9.5F);
        lblCinemaName.ForeColor = Color.FromArgb(15, 23, 42);
        lblCinemaName.Location = new Point(0, 10);
        lblCinemaName.Margin = new Padding(0, 10, 12, 4);
        lblCinemaName.Name = "lblCinemaName";
        lblCinemaName.Size = new Size(71, 21);
        lblCinemaName.TabIndex = 0;
        lblCinemaName.Text = "Tên rạp *";
        lblCinemaName.UseMnemonic = false;
        // 
        // rowCinemaName
        // 
        rowCinemaName.AutoSize = true;
        rowCinemaName.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        rowCinemaName.BackColor = Color.Transparent;
        rowCinemaName.Controls.Add(cinemaName);
        rowCinemaName.Controls.Add(errName);
        rowCinemaName.FlowDirection = FlowDirection.TopDown;
        rowCinemaName.Location = new Point(260, 6);
        rowCinemaName.Margin = new Padding(0, 6, 0, 4);
        rowCinemaName.Name = "rowCinemaName";
        rowCinemaName.Size = new Size(360, 55);
        rowCinemaName.TabIndex = 1;
        rowCinemaName.WrapContents = false;
        // 
        // cinemaName
        // 
        cinemaName.Font = new Font("Segoe UI", 9.5F);
        cinemaName.Location = new Point(0, 0);
        cinemaName.Margin = new Padding(0, 0, 0, 2);
        cinemaName.MaxLength = 120;
        cinemaName.Name = "cinemaName";
        cinemaName.PlaceholderText = "Tên rạp";
        cinemaName.Size = new Size(360, 29);
        cinemaName.TabIndex = 0;
        // 
        // errName
        // 
        errName.AutoSize = true;
        errName.Font = new Font("Segoe UI", 8.5F);
        errName.ForeColor = Color.FromArgb(220, 38, 38);
        errName.Location = new Point(0, 31);
        errName.Margin = new Padding(0, 0, 0, 4);
        errName.Name = "errName";
        errName.Size = new Size(0, 20);
        errName.TabIndex = 1;
        errName.UseMnemonic = false;
        errName.Visible = false;
        // 
        // lblHotline
        // 
        lblHotline.AutoSize = true;
        lblHotline.Font = new Font("Segoe UI", 9.5F);
        lblHotline.ForeColor = Color.FromArgb(15, 23, 42);
        lblHotline.Location = new Point(0, 75);
        lblHotline.Margin = new Padding(0, 10, 12, 4);
        lblHotline.Name = "lblHotline";
        lblHotline.Size = new Size(129, 21);
        lblHotline.TabIndex = 2;
        lblHotline.Text = "Hotline in trên vé";
        lblHotline.UseMnemonic = false;
        // 
        // rowHotline
        // 
        rowHotline.AutoSize = true;
        rowHotline.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        rowHotline.BackColor = Color.Transparent;
        rowHotline.Controls.Add(hotline);
        rowHotline.Controls.Add(errHotline);
        rowHotline.FlowDirection = FlowDirection.TopDown;
        rowHotline.Location = new Point(260, 71);
        rowHotline.Margin = new Padding(0, 6, 0, 4);
        rowHotline.Name = "rowHotline";
        rowHotline.Size = new Size(360, 55);
        rowHotline.TabIndex = 3;
        rowHotline.WrapContents = false;
        // 
        // hotline
        // 
        hotline.Font = new Font("Segoe UI", 9.5F);
        hotline.Location = new Point(0, 0);
        hotline.Margin = new Padding(0, 0, 0, 2);
        hotline.MaxLength = 24;
        hotline.Name = "hotline";
        hotline.PlaceholderText = "Hotline in trên vé";
        hotline.Size = new Size(360, 29);
        hotline.TabIndex = 0;
        // 
        // errHotline
        // 
        errHotline.AutoSize = true;
        errHotline.Font = new Font("Segoe UI", 8.5F);
        errHotline.ForeColor = Color.FromArgb(220, 38, 38);
        errHotline.Location = new Point(0, 31);
        errHotline.Margin = new Padding(0, 0, 0, 4);
        errHotline.MaximumSize = new Size(360, 0);
        errHotline.Name = "errHotline";
        errHotline.Size = new Size(0, 20);
        errHotline.TabIndex = 1;
        errHotline.UseMnemonic = false;
        errHotline.Visible = false;
        // 
        // lblAddress
        // 
        lblAddress.AutoSize = true;
        lblAddress.Font = new Font("Segoe UI", 9.5F);
        lblAddress.ForeColor = Color.FromArgb(15, 23, 42);
        lblAddress.Location = new Point(0, 140);
        lblAddress.Margin = new Padding(0, 10, 12, 4);
        lblAddress.Name = "lblAddress";
        lblAddress.Size = new Size(68, 21);
        lblAddress.TabIndex = 4;
        lblAddress.Text = "Địa chỉ *";
        lblAddress.UseMnemonic = false;
        // 
        // rowAddress
        // 
        rowAddress.AutoSize = true;
        rowAddress.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        rowAddress.BackColor = Color.Transparent;
        rowAddress.Controls.Add(address);
        rowAddress.Controls.Add(errAddress);
        rowAddress.FlowDirection = FlowDirection.TopDown;
        rowAddress.Location = new Point(260, 136);
        rowAddress.Margin = new Padding(0, 6, 0, 4);
        rowAddress.Name = "rowAddress";
        rowAddress.Size = new Size(360, 55);
        rowAddress.TabIndex = 5;
        rowAddress.WrapContents = false;
        // 
        // address
        // 
        address.Font = new Font("Segoe UI", 9.5F);
        address.Location = new Point(0, 0);
        address.Margin = new Padding(0, 0, 0, 2);
        address.MaxLength = 250;
        address.Name = "address";
        address.PlaceholderText = "Địa chỉ";
        address.Size = new Size(360, 29);
        address.TabIndex = 0;
        // 
        // errAddress
        // 
        errAddress.AutoSize = true;
        errAddress.Font = new Font("Segoe UI", 8.5F);
        errAddress.ForeColor = Color.FromArgb(220, 38, 38);
        errAddress.Location = new Point(0, 31);
        errAddress.Margin = new Padding(0, 0, 0, 4);
        errAddress.Name = "errAddress";
        errAddress.Size = new Size(0, 20);
        errAddress.TabIndex = 1;
        errAddress.UseMnemonic = false;
        errAddress.Visible = false;
        // 
        // lblLogo
        // 
        lblLogo.AutoSize = true;
        lblLogo.Font = new Font("Segoe UI", 9.5F);
        lblLogo.ForeColor = Color.FromArgb(15, 23, 42);
        lblLogo.Location = new Point(0, 209);
        lblLogo.Margin = new Padding(0, 14, 12, 4);
        lblLogo.Name = "lblLogo";
        lblLogo.Size = new Size(72, 21);
        lblLogo.TabIndex = 6;
        lblLogo.Text = "Logo rạp";
        // 
        // rowLogo
        // 
        rowLogo.AutoSize = true;
        rowLogo.BackColor = Color.Transparent;
        rowLogo.Controls.Add(chooseLogo);
        rowLogo.Controls.Add(logoFile);
        rowLogo.Location = new Point(260, 201);
        rowLogo.Margin = new Padding(0, 6, 0, 4);
        rowLogo.Name = "rowLogo";
        rowLogo.Size = new Size(234, 36);
        rowLogo.TabIndex = 7;
        rowLogo.WrapContents = false;
        // 
        // chooseLogo
        // 
        chooseLogo.BackColor = Color.White;
        chooseLogo.Cursor = Cursors.Hand;
        chooseLogo.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        chooseLogo.FlatStyle = FlatStyle.Flat;
        chooseLogo.Font = new Font("Segoe UI", 9F);
        chooseLogo.ForeColor = Color.FromArgb(15, 23, 42);
        chooseLogo.Location = new Point(0, 0);
        chooseLogo.Margin = new Padding(0, 0, 8, 0);
        chooseLogo.Name = "chooseLogo";
        chooseLogo.Size = new Size(120, 36);
        chooseLogo.TabIndex = 0;
        chooseLogo.Text = "Chọn logo…";
        chooseLogo.UseVisualStyleBackColor = false;
        // 
        // logoFile
        // 
        logoFile.AutoSize = true;
        logoFile.Font = new Font("Segoe UI", 8.5F);
        logoFile.ForeColor = Color.FromArgb(100, 116, 139);
        logoFile.Location = new Point(136, 10);
        logoFile.Margin = new Padding(8, 10, 0, 0);
        logoFile.Name = "logoFile";
        logoFile.Size = new Size(98, 20);
        logoFile.TabIndex = 1;
        logoFile.Text = "Chưa có logo";
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(880, 0);
        splitter.MinExtra = 360;
        splitter.MinSize = 300;
        splitter.Name = "splitter";
        splitter.Size = new Size(12, 573);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // ticketCard
        // 
        ticketCard.BackColor = Color.White;
        ticketCard.Controls.Add(lblTicketCard);
        ticketCard.Controls.Add(preview);
        ticketCard.Controls.Add(logoPreview);
        ticketCard.Controls.Add(save);
        ticketCard.Dock = DockStyle.Right;
        ticketCard.Location = new Point(892, 0);
        ticketCard.Name = "ticketCard";
        ticketCard.Padding = new Padding(18, 50, 18, 16);
        ticketCard.Size = new Size(340, 573);
        ticketCard.TabIndex = 2;
        // 
        // lblTicketCard
        // 
        lblTicketCard.AutoSize = true;
        lblTicketCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblTicketCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblTicketCard.Location = new Point(18, 18);
        lblTicketCard.Name = "lblTicketCard";
        lblTicketCard.Size = new Size(98, 23);
        lblTicketCard.TabIndex = 0;
        lblTicketCard.Text = "MẪU VÉ IN";
        lblTicketCard.UseMnemonic = false;
        // 
        // preview
        // 
        preview.BackColor = Color.FromArgb(241, 245, 249);
        preview.Dock = DockStyle.Top;
        preview.Font = new Font("Segoe UI", 9.5F);
        preview.ForeColor = Color.FromArgb(15, 23, 42);
        preview.Location = new Point(18, 160);
        preview.Name = "preview";
        preview.Size = new Size(304, 130);
        preview.TabIndex = 1;
        preview.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // logoPreview
        // 
        logoPreview.BackColor = Color.FromArgb(241, 245, 249);
        logoPreview.Dock = DockStyle.Top;
        logoPreview.Location = new Point(18, 50);
        logoPreview.Name = "logoPreview";
        logoPreview.Size = new Size(304, 110);
        logoPreview.SizeMode = PictureBoxSizeMode.Zoom;
        logoPreview.TabIndex = 2;
        logoPreview.TabStop = false;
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
        save.Location = new Point(18, 515);
        save.Name = "save";
        save.Size = new Size(304, 42);
        save.TabIndex = 3;
        save.Text = "LƯU THAY ĐỔI (F2)";
        save.UseVisualStyleBackColor = false;
        // 
        // CinemaSettingsView
        // 
        Name = "CinemaSettingsView";
        PageTitle = "Cấu hình rạp";
        Size = new Size(1232, 621);
        Body.ResumeLayout(false);
        leftPanel.ResumeLayout(false);
        hoursCard.ResumeLayout(false);
        hoursCard.PerformLayout();
        hourFields.ResumeLayout(false);
        hourFields.PerformLayout();
        rowBoxCloses.ResumeLayout(false);
        rowBoxCloses.PerformLayout();
        boxCloses.ResumeLayout(false);
        boxCloses.PerformLayout();
        infoCard.ResumeLayout(false);
        infoCard.PerformLayout();
        infoFields.ResumeLayout(false);
        infoFields.PerformLayout();
        rowCinemaName.ResumeLayout(false);
        rowCinemaName.PerformLayout();
        rowHotline.ResumeLayout(false);
        rowHotline.PerformLayout();
        rowAddress.ResumeLayout(false);
        rowAddress.PerformLayout();
        rowLogo.ResumeLayout(false);
        rowLogo.PerformLayout();
        ticketCard.ResumeLayout(false);
        ticketCard.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)logoPreview).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private Panel leftPanel;
    private Splitter splitter;
    private Panel ticketCard;
    private Panel hoursCard;
    private Panel cardGap;
    private Panel infoCard;
    private Label lblHoursCard;
    private TableLayoutPanel hourFields;
    private Label lblOpens;
    private DateTimePicker opens;
    private Label lblBoxCloses;
    private FlowLayoutPanel rowBoxCloses;
    private FlowLayoutPanel boxCloses;
    private Label hintBoxCloses;
    private DateTimePicker closes;
    private Label errHours;
    private Label lblInfoCard;
    private TableLayoutPanel infoFields;
    private Label lblCinemaName;
    private FlowLayoutPanel rowCinemaName;
    private Label lblHotline;
    private FlowLayoutPanel rowHotline;
    private Label lblAddress;
    private FlowLayoutPanel rowAddress;
    private Label lblLogo;
    private FlowLayoutPanel rowLogo;
    private TextBox cinemaName;
    private Label errName;
    private TextBox hotline;
    private Label errHotline;
    private TextBox address;
    private Label errAddress;
    private Button chooseLogo;
    private Label logoFile;
    private Label lblTicketCard;
    private Label preview;
    private PictureBox logoPreview;
    private Button save;
}
