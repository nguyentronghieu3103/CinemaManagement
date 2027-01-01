namespace Cinema.WinForms.Features.MovieManagement;

partial class MovieCatalogView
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
        DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
        listCard = new Panel();
        grid = new DataGridView();
        colTitle = new DataGridViewTextBoxColumn();
        colGenre = new DataGridViewTextBoxColumn();
        colMinutes = new DataGridViewTextBoxColumn();
        colAge = new DataGridViewTextBoxColumn();
        colDistributor = new DataGridViewTextBoxColumn();
        colLicense = new DataGridViewTextBoxColumn();
        colLicenseStatus = new DataGridViewTextBoxColumn();
        colRelease = new DataGridViewTextBoxColumn();
        colShowtimes = new DataGridViewTextBoxColumn();
        pager = new FlowLayoutPanel();
        next = new Button();
        pageLabel = new Label();
        prev = new Button();
        toolbar = new FlowLayoutPanel();
        search = new TextBox();
        filter = new ComboBox();
        add = new Button();
        splitter = new Splitter();
        detailCard = new Panel();
        fieldsScroll = new Panel();
        fields = new TableLayoutPanel();
        lblTitle = new Label();
        title = new TextBox();
        errTitle = new Label();
        lblGenre = new Label();
        genre = new TextBox();
        genreField = new Panel();
        openGenres = new Button();
        errGenre = new Label();
        lblDuration = new Label();
        duration = new NumericUpDown();
        lblAgeRating = new Label();
        ageRating = new ComboBox();
        lblReleaseDate = new Label();
        releaseDate = new DateTimePicker();
        errReleaseDate = new Label();
        lblPosterUrl = new Label();
        posterUrl = new TextBox();
        errPosterUrl = new Label();
        lblTrailerUrl = new Label();
        trailerUrl = new TextBox();
        errTrailerUrl = new Label();
        lblCastText = new Label();
        castText = new TextBox();
        lblSynopsis = new Label();
        synopsis = new TextBox();
        licenseSection = new Label();
        lblDistributor = new Label();
        distributor = new ComboBox();
        lblContractNumber = new Label();
        contractNumber = new TextBox();
        lblLicenseStart = new Label();
        licenseStart = new DateTimePicker();
        lblLicenseEnd = new Label();
        licenseEnd = new DateTimePicker();
        errLicenseDates = new Label();
        lblLicenseStatus = new Label();
        licenseStatus = new ComboBox();
        licenseInfo = new Label();
        save = new Button();
        toggleStopped = new Button();
        deleteMovie = new Button();
        createMovie = new Button();
        detailTitle = new Label();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pager.SuspendLayout();
        toolbar.SuspendLayout();
        detailCard.SuspendLayout();
        fieldsScroll.SuspendLayout();
        fields.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)duration).BeginInit();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(listCard);
        Body.Controls.Add(splitter);
        Body.Controls.Add(detailCard);
        Body.Size = new Size(1232, 543);
        // 
        // listCard
        // 
        listCard.BackColor = Color.White;
        listCard.Controls.Add(grid);
        listCard.Controls.Add(pager);
        listCard.Controls.Add(toolbar);
        listCard.Dock = DockStyle.Fill;
        listCard.Location = new Point(0, 0);
        listCard.Name = "listCard";
        listCard.Padding = new Padding(18, 16, 18, 16);
        listCard.Size = new Size(750, 543);
        listCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.AllowUserToAddRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle1.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle1.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        grid.ColumnHeadersHeight = 38;
        grid.Columns.AddRange(new DataGridViewColumn[] { colTitle, colGenre, colMinutes, colAge, colDistributor, colLicense, colLicenseStatus, colRelease, colShowtimes });
        dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle2.BackColor = Color.White;
        dataGridViewCellStyle2.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle2.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        grid.Dock = DockStyle.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(18, 64);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 51;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(714, 419);
        grid.TabIndex = 0;
        // 
        // colTitle
        // 
        colTitle.FillWeight = 150F;
        colTitle.HeaderText = "Tên phim";
        colTitle.MinimumWidth = 6;
        colTitle.Name = "colTitle";
        colTitle.ReadOnly = true;
        // 
        // colGenre
        // 
        colGenre.FillWeight = 75F;
        colGenre.HeaderText = "Thể loại";
        colGenre.MinimumWidth = 6;
        colGenre.Name = "colGenre";
        colGenre.ReadOnly = true;
        // 
        // colMinutes
        // 
        colMinutes.FillWeight = 40F;
        colMinutes.HeaderText = "Phút";
        colMinutes.MinimumWidth = 6;
        colMinutes.Name = "colMinutes";
        colMinutes.ReadOnly = true;
        // 
        // colAge
        // 
        colAge.FillWeight = 40F;
        colAge.HeaderText = "Tuổi";
        colAge.MinimumWidth = 6;
        colAge.Name = "colAge";
        colAge.ReadOnly = true;
        // 
        // colDistributor
        // 
        colDistributor.HeaderText = "Nhà phát hành";
        colDistributor.MinimumWidth = 6;
        colDistributor.Name = "colDistributor";
        colDistributor.ReadOnly = true;
        // 
        // colLicense
        // 
        colLicense.FillWeight = 130F;
        colLicense.HeaderText = "Bản quyền";
        colLicense.MinimumWidth = 6;
        colLicense.Name = "colLicense";
        colLicense.ReadOnly = true;
        // 
        // colLicenseStatus
        // 
        colLicenseStatus.FillWeight = 85F;
        colLicenseStatus.HeaderText = "Cấp phép";
        colLicenseStatus.MinimumWidth = 6;
        colLicenseStatus.Name = "colLicenseStatus";
        colLicenseStatus.ReadOnly = true;
        // 
        // colRelease
        // 
        colRelease.FillWeight = 115F;
        colRelease.HeaderText = "Trạng thái chiếu";
        colRelease.MinimumWidth = 6;
        colRelease.Name = "colRelease";
        colRelease.ReadOnly = true;
        // 
        // colShowtimes
        // 
        colShowtimes.FillWeight = 65F;
        colShowtimes.HeaderText = "Suất (sắp/tổng)";
        colShowtimes.MinimumWidth = 6;
        colShowtimes.Name = "colShowtimes";
        colShowtimes.ReadOnly = true;
        // 
        // pager
        // 
        pager.Controls.Add(next);
        pager.Controls.Add(pageLabel);
        pager.Controls.Add(prev);
        pager.Dock = DockStyle.Bottom;
        pager.FlowDirection = FlowDirection.RightToLeft;
        pager.Location = new Point(18, 483);
        pager.Name = "pager";
        pager.Padding = new Padding(0, 6, 0, 0);
        pager.Size = new Size(714, 44);
        pager.TabIndex = 1;
        // 
        // next
        // 
        next.BackColor = Color.White;
        next.Cursor = Cursors.Hand;
        next.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        next.FlatStyle = FlatStyle.Flat;
        next.Font = new Font("Segoe UI", 9F);
        next.ForeColor = Color.FromArgb(15, 23, 42);
        next.Location = new Point(666, 6);
        next.Margin = new Padding(0, 0, 8, 0);
        next.Name = "next";
        next.Size = new Size(40, 36);
        next.TabIndex = 0;
        next.Text = "›";
        next.UseVisualStyleBackColor = false;
        // 
        // pageLabel
        // 
        pageLabel.AutoSize = true;
        pageLabel.ForeColor = Color.FromArgb(100, 116, 139);
        pageLabel.Location = new Point(658, 16);
        pageLabel.Margin = new Padding(8, 10, 8, 0);
        pageLabel.Name = "pageLabel";
        pageLabel.Size = new Size(0, 21);
        pageLabel.TabIndex = 1;
        // 
        // prev
        // 
        prev.BackColor = Color.White;
        prev.Cursor = Cursors.Hand;
        prev.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        prev.FlatStyle = FlatStyle.Flat;
        prev.Font = new Font("Segoe UI", 9F);
        prev.ForeColor = Color.FromArgb(15, 23, 42);
        prev.Location = new Point(602, 6);
        prev.Margin = new Padding(0, 0, 8, 0);
        prev.Name = "prev";
        prev.Size = new Size(40, 36);
        prev.TabIndex = 2;
        prev.Text = "‹";
        prev.UseVisualStyleBackColor = false;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(search);
        toolbar.Controls.Add(filter);
        toolbar.Controls.Add(add);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(714, 48);
        toolbar.TabIndex = 2;
        toolbar.WrapContents = false;
        // 
        // search
        // 
        search.Font = new Font("Segoe UI", 9.5F);
        search.Location = new Point(0, 4);
        search.Margin = new Padding(0, 4, 8, 0);
        search.MaxLength = 100;
        search.Name = "search";
        search.PlaceholderText = "Tìm tên phim, thể loại…";
        search.Size = new Size(220, 29);
        search.TabIndex = 0;
        // 
        // filter
        // 
        filter.DropDownStyle = ComboBoxStyle.DropDownList;
        filter.Font = new Font("Segoe UI", 9.5F);
        filter.Location = new Point(228, 4);
        filter.Margin = new Padding(0, 4, 8, 0);
        filter.Name = "filter";
        filter.Size = new Size(195, 29);
        filter.TabIndex = 1;
        // 
        // add
        // 
        add.BackColor = Color.FromArgb(37, 99, 235);
        add.Cursor = Cursors.Hand;
        add.FlatAppearance.BorderSize = 0;
        add.FlatStyle = FlatStyle.Flat;
        add.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        add.ForeColor = Color.White;
        add.Location = new Point(431, 0);
        add.Margin = new Padding(0, 0, 8, 0);
        add.Name = "add";
        add.Size = new Size(120, 36);
        add.TabIndex = 2;
        add.Text = "+ Thêm phim";
        add.UseVisualStyleBackColor = false;
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(750, 0);
        splitter.MinExtra = 360;
        splitter.MinSize = 300;
        splitter.Name = "splitter";
        splitter.Size = new Size(12, 543);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // detailCard
        // 
        detailCard.BackColor = Color.White;
        detailCard.Controls.Add(fieldsScroll);
        detailCard.Controls.Add(detailTitle);
        detailCard.Dock = DockStyle.Right;
        detailCard.Location = new Point(762, 0);
        detailCard.Name = "detailCard";
        detailCard.Padding = new Padding(18, 50, 8, 12);
        detailCard.Size = new Size(470, 543);
        detailCard.TabIndex = 2;
        // 
        // fieldsScroll
        // 
        fieldsScroll.AutoScroll = true;
        fieldsScroll.BackColor = Color.Transparent;
        fieldsScroll.Controls.Add(fields);
        fieldsScroll.Dock = DockStyle.Fill;
        fieldsScroll.Location = new Point(18, 50);
        fieldsScroll.Name = "fieldsScroll";
        fieldsScroll.Size = new Size(444, 481);
        fieldsScroll.TabIndex = 1;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblTitle, 0, 0);
        fields.Controls.Add(title, 0, 1);
        fields.Controls.Add(errTitle, 0, 2);
        fields.Controls.Add(lblGenre, 0, 3);
        fields.Controls.Add(genreField, 0, 4);
        fields.Controls.Add(errGenre, 0, 5);
        fields.Controls.Add(lblDuration, 0, 6);
        fields.Controls.Add(duration, 0, 7);
        fields.Controls.Add(lblAgeRating, 0, 8);
        fields.Controls.Add(ageRating, 0, 9);
        fields.Controls.Add(lblReleaseDate, 0, 10);
        fields.Controls.Add(releaseDate, 0, 11);
        fields.Controls.Add(errReleaseDate, 0, 12);
        fields.Controls.Add(lblPosterUrl, 0, 13);
        fields.Controls.Add(posterUrl, 0, 14);
        fields.Controls.Add(errPosterUrl, 0, 15);
        fields.Controls.Add(lblTrailerUrl, 0, 16);
        fields.Controls.Add(trailerUrl, 0, 17);
        fields.Controls.Add(errTrailerUrl, 0, 18);
        fields.Controls.Add(lblCastText, 0, 19);
        fields.Controls.Add(castText, 0, 20);
        fields.Controls.Add(lblSynopsis, 0, 21);
        fields.Controls.Add(synopsis, 0, 22);
        fields.Controls.Add(licenseSection, 0, 23);
        fields.Controls.Add(lblDistributor, 0, 24);
        fields.Controls.Add(distributor, 0, 25);
        fields.Controls.Add(lblContractNumber, 0, 26);
        fields.Controls.Add(contractNumber, 0, 27);
        fields.Controls.Add(lblLicenseStart, 0, 28);
        fields.Controls.Add(licenseStart, 0, 29);
        fields.Controls.Add(lblLicenseEnd, 0, 30);
        fields.Controls.Add(licenseEnd, 0, 31);
        fields.Controls.Add(errLicenseDates, 0, 32);
        fields.Controls.Add(lblLicenseStatus, 0, 33);
        fields.Controls.Add(licenseStatus, 0, 34);
        fields.Controls.Add(licenseInfo, 0, 35);
        fields.Controls.Add(save, 0, 36);
        fields.Controls.Add(toggleStopped, 0, 37);
        fields.Controls.Add(deleteMovie, 0, 38);
        fields.Controls.Add(createMovie, 0, 39);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(0, 0);
        fields.Name = "fields";
        fields.RowCount = 39;
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.Size = new Size(423, 1294);
        fields.TabIndex = 0;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 8.5F);
        lblTitle.ForeColor = Color.FromArgb(100, 116, 139);
        lblTitle.Location = new Point(0, 8);
        lblTitle.Margin = new Padding(0, 8, 0, 2);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(80, 20);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Tên phim *";
        lblTitle.UseMnemonic = false;
        // 
        // title
        // 
        title.Dock = DockStyle.Top;
        title.Font = new Font("Segoe UI", 9.5F);
        title.Location = new Point(0, 30);
        title.Margin = new Padding(0, 0, 0, 2);
        title.MaxLength = 200;
        title.Name = "title";
        title.Size = new Size(423, 29);
        title.TabIndex = 1;
        // 
        // errTitle
        // 
        errTitle.AutoSize = true;
        errTitle.Font = new Font("Segoe UI", 8.5F);
        errTitle.ForeColor = Color.FromArgb(220, 38, 38);
        errTitle.Location = new Point(0, 61);
        errTitle.Margin = new Padding(0, 0, 0, 4);
        errTitle.Name = "errTitle";
        errTitle.Size = new Size(0, 20);
        errTitle.TabIndex = 2;
        errTitle.UseMnemonic = false;
        errTitle.Visible = false;
        // 
        // lblGenre
        // 
        lblGenre.AutoSize = true;
        lblGenre.Font = new Font("Segoe UI", 8.5F);
        lblGenre.ForeColor = Color.FromArgb(100, 116, 139);
        lblGenre.Location = new Point(0, 93);
        lblGenre.Margin = new Padding(0, 8, 0, 2);
        lblGenre.Name = "lblGenre";
        lblGenre.Size = new Size(72, 20);
        lblGenre.TabIndex = 3;
        lblGenre.Text = "Thể loại *";
        lblGenre.UseMnemonic = false;
        // 
        // genre
        // 
        genreField.Dock = DockStyle.Top;
        genreField.Margin = new Padding(0, 0, 0, 2);
        genreField.Size = new Size(423, 29);
        genreField.TabIndex = 4;
        genreField.Controls.Add(genre);
        genreField.Controls.Add(openGenres);
        openGenres.Dock = DockStyle.Right;
        openGenres.Width = 32;
        openGenres.Text = "▼";
        openGenres.TabIndex = 1;
        openGenres.AccessibleName = "Chọn nhiều thể loại";
        openGenres.UseVisualStyleBackColor = true;
        genre.Dock = DockStyle.Fill;
        genre.Font = new Font("Segoe UI", 9.5F);
        genre.Location = new Point(0, 115);
        genre.Margin = new Padding(0, 0, 0, 2);
        genre.MaxLength = 80;
        genre.Name = "genre";
        genre.PlaceholderText = "Chọn thể loại hoặc nhập thêm…";
        genre.Size = new Size(423, 29);
        genre.TabIndex = 0;
        // 
        // errGenre
        // 
        errGenre.AutoSize = true;
        errGenre.Font = new Font("Segoe UI", 8.5F);
        errGenre.ForeColor = Color.FromArgb(220, 38, 38);
        errGenre.Location = new Point(0, 146);
        errGenre.Margin = new Padding(0, 0, 0, 4);
        errGenre.Name = "errGenre";
        errGenre.Size = new Size(0, 20);
        errGenre.TabIndex = 5;
        errGenre.UseMnemonic = false;
        errGenre.Visible = false;
        // 
        // lblDuration
        // 
        lblDuration.AutoSize = true;
        lblDuration.Font = new Font("Segoe UI", 8.5F);
        lblDuration.ForeColor = Color.FromArgb(100, 116, 139);
        lblDuration.Location = new Point(0, 178);
        lblDuration.Margin = new Padding(0, 8, 0, 2);
        lblDuration.Name = "lblDuration";
        lblDuration.Size = new Size(135, 20);
        lblDuration.TabIndex = 6;
        lblDuration.Text = "Thời lượng (phút) *";
        lblDuration.UseMnemonic = false;
        // 
        // duration
        // 
        duration.Dock = DockStyle.Top;
        duration.Font = new Font("Segoe UI", 9.5F);
        duration.Location = new Point(0, 200);
        duration.Margin = new Padding(0, 0, 0, 2);
        duration.Maximum = new decimal(new int[] { 600, 0, 0, 0 });
        duration.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        duration.Name = "duration";
        duration.Size = new Size(423, 29);
        duration.TabIndex = 7;
        duration.TextAlign = HorizontalAlignment.Right;
        duration.ThousandsSeparator = true;
        duration.Value = new decimal(new int[] { 100, 0, 0, 0 });
        // 
        // lblAgeRating
        // 
        lblAgeRating.AutoSize = true;
        lblAgeRating.Font = new Font("Segoe UI", 8.5F);
        lblAgeRating.ForeColor = Color.FromArgb(100, 116, 139);
        lblAgeRating.Location = new Point(0, 239);
        lblAgeRating.Margin = new Padding(0, 8, 0, 2);
        lblAgeRating.Name = "lblAgeRating";
        lblAgeRating.Size = new Size(122, 20);
        lblAgeRating.TabIndex = 8;
        lblAgeRating.Text = "Phân loại độ tuổi";
        lblAgeRating.UseMnemonic = false;
        // 
        // ageRating
        // 
        ageRating.Dock = DockStyle.Top;
        ageRating.DropDownStyle = ComboBoxStyle.DropDownList;
        ageRating.Font = new Font("Segoe UI", 9.5F);
        ageRating.Items.AddRange(new object[] { "P", "K", "C13", "C16", "C18" });
        ageRating.Location = new Point(0, 261);
        ageRating.Margin = new Padding(0, 0, 0, 2);
        ageRating.Name = "ageRating";
        ageRating.Size = new Size(423, 29);
        ageRating.TabIndex = 9;
        // 
        // lblReleaseDate
        // 
        lblReleaseDate.AutoSize = true;
        lblReleaseDate.Font = new Font("Segoe UI", 8.5F);
        lblReleaseDate.ForeColor = Color.FromArgb(100, 116, 139);
        lblReleaseDate.Location = new Point(0, 300);
        lblReleaseDate.Margin = new Padding(0, 8, 0, 2);
        lblReleaseDate.Name = "lblReleaseDate";
        lblReleaseDate.Size = new Size(258, 20);
        lblReleaseDate.TabIndex = 10;
        lblReleaseDate.Text = "Ngày khởi chiếu (bỏ tick nếu chưa có)";
        lblReleaseDate.UseMnemonic = false;
        // 
        // releaseDate
        // 
        releaseDate.Checked = false;
        releaseDate.CustomFormat = "dd/MM/yyyy";
        releaseDate.Dock = DockStyle.Top;
        releaseDate.Font = new Font("Segoe UI", 9.5F);
        releaseDate.Format = DateTimePickerFormat.Custom;
        releaseDate.Location = new Point(0, 322);
        releaseDate.Margin = new Padding(0, 0, 0, 2);
        releaseDate.Name = "releaseDate";
        releaseDate.ShowCheckBox = true;
        releaseDate.Size = new Size(423, 29);
        releaseDate.TabIndex = 11;
        // 
        // errReleaseDate
        // 
        errReleaseDate.AutoSize = true;
        errReleaseDate.Font = new Font("Segoe UI", 8.5F);
        errReleaseDate.ForeColor = Color.FromArgb(220, 38, 38);
        errReleaseDate.Location = new Point(0, 353);
        errReleaseDate.Margin = new Padding(0, 0, 0, 4);
        errReleaseDate.Name = "errReleaseDate";
        errReleaseDate.Size = new Size(0, 20);
        errReleaseDate.TabIndex = 12;
        errReleaseDate.UseMnemonic = false;
        errReleaseDate.Visible = false;
        // 
        // lblPosterUrl
        // 
        lblPosterUrl.AutoSize = true;
        lblPosterUrl.Font = new Font("Segoe UI", 8.5F);
        lblPosterUrl.ForeColor = Color.FromArgb(100, 116, 139);
        lblPosterUrl.Location = new Point(0, 385);
        lblPosterUrl.Margin = new Padding(0, 8, 0, 2);
        lblPosterUrl.Name = "lblPosterUrl";
        lblPosterUrl.Size = new Size(89, 20);
        lblPosterUrl.TabIndex = 13;
        lblPosterUrl.Text = "Poster (URL)";
        lblPosterUrl.UseMnemonic = false;
        // 
        // posterUrl
        // 
        posterUrl.Dock = DockStyle.Top;
        posterUrl.Font = new Font("Segoe UI", 9.5F);
        posterUrl.Location = new Point(0, 407);
        posterUrl.Margin = new Padding(0, 0, 0, 2);
        posterUrl.MaxLength = 1000;
        posterUrl.Name = "posterUrl";
        posterUrl.PlaceholderText = "/images/posters/… hoặc https://…";
        posterUrl.Size = new Size(423, 29);
        posterUrl.TabIndex = 14;
        // 
        // errPosterUrl
        // 
        errPosterUrl.AutoSize = true;
        errPosterUrl.Font = new Font("Segoe UI", 8.5F);
        errPosterUrl.ForeColor = Color.FromArgb(220, 38, 38);
        errPosterUrl.Location = new Point(0, 438);
        errPosterUrl.Margin = new Padding(0, 0, 0, 4);
        errPosterUrl.MaximumSize = new Size(390, 0);
        errPosterUrl.Name = "errPosterUrl";
        errPosterUrl.Size = new Size(0, 20);
        errPosterUrl.TabIndex = 15;
        errPosterUrl.UseMnemonic = false;
        errPosterUrl.Visible = false;
        // 
        // lblTrailerUrl
        // 
        lblTrailerUrl.AutoSize = true;
        lblTrailerUrl.Font = new Font("Segoe UI", 8.5F);
        lblTrailerUrl.ForeColor = Color.FromArgb(100, 116, 139);
        lblTrailerUrl.Location = new Point(0, 470);
        lblTrailerUrl.Margin = new Padding(0, 8, 0, 2);
        lblTrailerUrl.Name = "lblTrailerUrl";
        lblTrailerUrl.Size = new Size(90, 20);
        lblTrailerUrl.TabIndex = 16;
        lblTrailerUrl.Text = "Trailer (URL)";
        lblTrailerUrl.UseMnemonic = false;
        // 
        // trailerUrl
        // 
        trailerUrl.Dock = DockStyle.Top;
        trailerUrl.Font = new Font("Segoe UI", 9.5F);
        trailerUrl.Location = new Point(0, 492);
        trailerUrl.Margin = new Padding(0, 0, 0, 2);
        trailerUrl.MaxLength = 1000;
        trailerUrl.Name = "trailerUrl";
        trailerUrl.PlaceholderText = "https://youtu.be/…";
        trailerUrl.Size = new Size(423, 29);
        trailerUrl.TabIndex = 17;
        // 
        // errTrailerUrl
        // 
        errTrailerUrl.AutoSize = true;
        errTrailerUrl.Font = new Font("Segoe UI", 8.5F);
        errTrailerUrl.ForeColor = Color.FromArgb(220, 38, 38);
        errTrailerUrl.Location = new Point(0, 523);
        errTrailerUrl.Margin = new Padding(0, 0, 0, 4);
        errTrailerUrl.MaximumSize = new Size(390, 0);
        errTrailerUrl.Name = "errTrailerUrl";
        errTrailerUrl.Size = new Size(0, 20);
        errTrailerUrl.TabIndex = 18;
        errTrailerUrl.UseMnemonic = false;
        errTrailerUrl.Visible = false;
        // 
        // lblCastText
        // 
        lblCastText.AutoSize = true;
        lblCastText.Font = new Font("Segoe UI", 8.5F);
        lblCastText.ForeColor = Color.FromArgb(100, 116, 139);
        lblCastText.Location = new Point(0, 555);
        lblCastText.Margin = new Padding(0, 8, 0, 2);
        lblCastText.Name = "lblCastText";
        lblCastText.Size = new Size(71, 20);
        lblCastText.TabIndex = 19;
        lblCastText.Text = "Diễn viên";
        lblCastText.UseMnemonic = false;
        // 
        // castText
        // 
        castText.Dock = DockStyle.Top;
        castText.Location = new Point(0, 577);
        castText.Margin = new Padding(0, 0, 0, 2);
        castText.MaxLength = 600;
        castText.Multiline = true;
        castText.Name = "castText";
        castText.ScrollBars = ScrollBars.Vertical;
        castText.Size = new Size(423, 48);
        castText.TabIndex = 20;
        // 
        // lblSynopsis
        // 
        lblSynopsis.AutoSize = true;
        lblSynopsis.Font = new Font("Segoe UI", 8.5F);
        lblSynopsis.ForeColor = Color.FromArgb(100, 116, 139);
        lblSynopsis.Location = new Point(0, 635);
        lblSynopsis.Margin = new Padding(0, 8, 0, 2);
        lblSynopsis.Name = "lblSynopsis";
        lblSynopsis.Size = new Size(123, 20);
        lblSynopsis.TabIndex = 21;
        lblSynopsis.Text = "Tóm tắt nội dung";
        lblSynopsis.UseMnemonic = false;
        // 
        // synopsis
        // 
        synopsis.Dock = DockStyle.Top;
        synopsis.Location = new Point(0, 657);
        synopsis.Margin = new Padding(0, 0, 0, 2);
        synopsis.Multiline = true;
        synopsis.Name = "synopsis";
        synopsis.ScrollBars = ScrollBars.Vertical;
        synopsis.Size = new Size(423, 80);
        synopsis.TabIndex = 22;
        // 
        // licenseSection
        // 
        licenseSection.AutoSize = true;
        licenseSection.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        licenseSection.ForeColor = Color.FromArgb(15, 23, 42);
        licenseSection.Location = new Point(0, 757);
        licenseSection.Margin = new Padding(0, 18, 0, 2);
        licenseSection.Name = "licenseSection";
        licenseSection.Size = new Size(193, 23);
        licenseSection.TabIndex = 23;
        licenseSection.Text = "CẤP PHÉP BẢN QUYỀN";
        licenseSection.UseMnemonic = false;
        // 
        // lblDistributor
        // 
        lblDistributor.AutoSize = true;
        lblDistributor.Font = new Font("Segoe UI", 8.5F);
        lblDistributor.ForeColor = Color.FromArgb(100, 116, 139);
        lblDistributor.Location = new Point(0, 790);
        lblDistributor.Margin = new Padding(0, 8, 0, 2);
        lblDistributor.Name = "lblDistributor";
        lblDistributor.Size = new Size(106, 20);
        lblDistributor.TabIndex = 24;
        lblDistributor.Text = "Nhà phát hành";
        lblDistributor.UseMnemonic = false;
        // 
        // distributor
        // 
        distributor.Dock = DockStyle.Top;
        distributor.Location = new Point(0, 812);
        distributor.Margin = new Padding(0, 0, 0, 2);
        distributor.MaxLength = 160;
        distributor.Name = "distributor";
        distributor.Size = new Size(423, 29);
        distributor.TabIndex = 25;
        // 
        // lblContractNumber
        // 
        lblContractNumber.AutoSize = true;
        lblContractNumber.Font = new Font("Segoe UI", 8.5F);
        lblContractNumber.ForeColor = Color.FromArgb(100, 116, 139);
        lblContractNumber.Location = new Point(0, 850);
        lblContractNumber.Margin = new Padding(0, 8, 0, 2);
        lblContractNumber.Name = "lblContractNumber";
        lblContractNumber.Size = new Size(95, 20);
        lblContractNumber.TabIndex = 26;
        lblContractNumber.Text = "Số hợp đồng";
        lblContractNumber.UseMnemonic = false;
        // 
        // contractNumber
        // 
        contractNumber.Dock = DockStyle.Top;
        contractNumber.Font = new Font("Segoe UI", 9.5F);
        contractNumber.Location = new Point(0, 872);
        contractNumber.Margin = new Padding(0, 0, 0, 2);
        contractNumber.MaxLength = 80;
        contractNumber.Name = "contractNumber";
        contractNumber.PlaceholderText = "Số hợp đồng phát hành";
        contractNumber.Size = new Size(423, 29);
        contractNumber.TabIndex = 27;
        // 
        // lblLicenseStart
        // 
        lblLicenseStart.AutoSize = true;
        lblLicenseStart.Font = new Font("Segoe UI", 8.5F);
        lblLicenseStart.ForeColor = Color.FromArgb(100, 116, 139);
        lblLicenseStart.Location = new Point(0, 911);
        lblLicenseStart.Margin = new Padding(0, 8, 0, 2);
        lblLicenseStart.Name = "lblLicenseStart";
        lblLicenseStart.Size = new Size(132, 20);
        lblLicenseStart.TabIndex = 28;
        lblLicenseStart.Text = "Bản quyền từ ngày";
        lblLicenseStart.UseMnemonic = false;
        // 
        // licenseStart
        // 
        licenseStart.Checked = false;
        licenseStart.CustomFormat = "dd/MM/yyyy";
        licenseStart.Dock = DockStyle.Top;
        licenseStart.Font = new Font("Segoe UI", 9.5F);
        licenseStart.Format = DateTimePickerFormat.Custom;
        licenseStart.Location = new Point(0, 933);
        licenseStart.Margin = new Padding(0, 0, 0, 2);
        licenseStart.Name = "licenseStart";
        licenseStart.ShowCheckBox = true;
        licenseStart.Size = new Size(423, 29);
        licenseStart.TabIndex = 29;
        // 
        // lblLicenseEnd
        // 
        lblLicenseEnd.AutoSize = true;
        lblLicenseEnd.Font = new Font("Segoe UI", 8.5F);
        lblLicenseEnd.ForeColor = Color.FromArgb(100, 116, 139);
        lblLicenseEnd.Location = new Point(0, 972);
        lblLicenseEnd.Margin = new Padding(0, 8, 0, 2);
        lblLicenseEnd.Name = "lblLicenseEnd";
        lblLicenseEnd.Size = new Size(72, 20);
        lblLicenseEnd.TabIndex = 30;
        lblLicenseEnd.Text = "Đến ngày";
        lblLicenseEnd.UseMnemonic = false;
        // 
        // licenseEnd
        // 
        licenseEnd.Checked = false;
        licenseEnd.CustomFormat = "dd/MM/yyyy";
        licenseEnd.Dock = DockStyle.Top;
        licenseEnd.Font = new Font("Segoe UI", 9.5F);
        licenseEnd.Format = DateTimePickerFormat.Custom;
        licenseEnd.Location = new Point(0, 994);
        licenseEnd.Margin = new Padding(0, 0, 0, 2);
        licenseEnd.Name = "licenseEnd";
        licenseEnd.ShowCheckBox = true;
        licenseEnd.Size = new Size(423, 29);
        licenseEnd.TabIndex = 31;
        // 
        // errLicenseDates
        // 
        errLicenseDates.AutoSize = true;
        errLicenseDates.Font = new Font("Segoe UI", 8.5F);
        errLicenseDates.ForeColor = Color.FromArgb(220, 38, 38);
        errLicenseDates.Location = new Point(0, 1025);
        errLicenseDates.Margin = new Padding(0, 0, 0, 4);
        errLicenseDates.Name = "errLicenseDates";
        errLicenseDates.Size = new Size(0, 20);
        errLicenseDates.TabIndex = 32;
        errLicenseDates.UseMnemonic = false;
        errLicenseDates.Visible = false;
        // 
        // lblLicenseStatus
        // 
        lblLicenseStatus.AutoSize = true;
        lblLicenseStatus.Font = new Font("Segoe UI", 8.5F);
        lblLicenseStatus.ForeColor = Color.FromArgb(100, 116, 139);
        lblLicenseStatus.Location = new Point(0, 1057);
        lblLicenseStatus.Margin = new Padding(0, 8, 0, 2);
        lblLicenseStatus.Name = "lblLicenseStatus";
        lblLicenseStatus.Size = new Size(141, 20);
        lblLicenseStatus.TabIndex = 33;
        lblLicenseStatus.Text = "Trạng thái cấp phép";
        lblLicenseStatus.UseMnemonic = false;
        // 
        // licenseStatus
        // 
        licenseStatus.Dock = DockStyle.Top;
        licenseStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        licenseStatus.Font = new Font("Segoe UI", 9.5F);
        licenseStatus.Location = new Point(0, 1079);
        licenseStatus.Margin = new Padding(0, 0, 0, 2);
        licenseStatus.Name = "licenseStatus";
        licenseStatus.Size = new Size(423, 29);
        licenseStatus.TabIndex = 34;
        // 
        // licenseInfo
        // 
        licenseInfo.AutoSize = true;
        licenseInfo.Font = new Font("Segoe UI", 8.5F);
        licenseInfo.ForeColor = Color.FromArgb(100, 116, 139);
        licenseInfo.Location = new Point(0, 1118);
        licenseInfo.Margin = new Padding(0, 8, 0, 0);
        licenseInfo.MaximumSize = new Size(330, 0);
        licenseInfo.Name = "licenseInfo";
        licenseInfo.Size = new Size(0, 20);
        licenseInfo.TabIndex = 35;
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(22, 163, 74);
        save.Cursor = Cursors.Hand;
        save.Dock = DockStyle.Top;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(0, 1150);
        save.Margin = new Padding(0, 12, 0, 0);
        save.Name = "save";
        save.Size = new Size(423, 38);
        save.TabIndex = 36;
        save.Text = "LƯU PHIM VÀ BẢN QUYỀN (F2)";
        save.UseVisualStyleBackColor = false;
        // 
        // toggleStopped
        // 
        toggleStopped.BackColor = Color.White;
        toggleStopped.Cursor = Cursors.Hand;
        toggleStopped.Dock = DockStyle.Top;
        toggleStopped.FlatAppearance.BorderColor = Color.FromArgb(37, 99, 235);
        toggleStopped.FlatStyle = FlatStyle.Flat;
        toggleStopped.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        toggleStopped.ForeColor = Color.FromArgb(37, 99, 235);
        toggleStopped.Location = new Point(0, 1200);
        toggleStopped.Margin = new Padding(0, 12, 0, 0);
        toggleStopped.Name = "toggleStopped";
        toggleStopped.Size = new Size(423, 38);
        toggleStopped.TabIndex = 37;
        toggleStopped.Text = "Ngừng chiếu";
        toggleStopped.UseVisualStyleBackColor = false;
        // 
        // deleteMovie
        // 
        deleteMovie.BackColor = Color.White;
        deleteMovie.Cursor = Cursors.Hand;
        deleteMovie.Dock = DockStyle.Top;
        deleteMovie.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        deleteMovie.FlatStyle = FlatStyle.Flat;
        deleteMovie.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        deleteMovie.ForeColor = Color.FromArgb(220, 38, 38);
        deleteMovie.Location = new Point(0, 1256);
        deleteMovie.Margin = new Padding(0, 18, 0, 0);
        deleteMovie.Name = "deleteMovie";
        deleteMovie.Size = new Size(423, 38);
        deleteMovie.TabIndex = 38;
        deleteMovie.Text = "Xóa phim khỏi danh mục";
        deleteMovie.UseVisualStyleBackColor = false;
        // 
        // createMovie
        // 
        createMovie.BackColor = Color.FromArgb(22, 163, 74);
        createMovie.Cursor = Cursors.Hand;
        createMovie.Dock = DockStyle.Top;
        createMovie.FlatAppearance.BorderSize = 0;
        createMovie.FlatStyle = FlatStyle.Flat;
        createMovie.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        createMovie.ForeColor = Color.White;
        createMovie.Location = new Point(0, 1306);
        createMovie.Margin = new Padding(0, 12, 0, 0);
        createMovie.Name = "createMovie";
        createMovie.Size = new Size(423, 38);
        createMovie.TabIndex = 39;
        createMovie.Text = "THÊM PHIM (F2)";
        createMovie.UseVisualStyleBackColor = false;
        // 
        // detailTitle
        // 
        detailTitle.AutoSize = true;
        detailTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        detailTitle.ForeColor = Color.FromArgb(15, 23, 42);
        detailTitle.Location = new Point(18, 18);
        detailTitle.Name = "detailTitle";
        detailTitle.Size = new Size(146, 23);
        detailTitle.TabIndex = 0;
        detailTitle.Text = "THÊM PHIM MỚI";
        detailTitle.UseMnemonic = false;
        // 
        // MovieCatalogView
        // 
        Name = "MovieCatalogView";
        PageTitle = "Quản lý danh mục phim";
        Size = new Size(1232, 591);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pager.ResumeLayout(false);
        pager.PerformLayout();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        detailCard.ResumeLayout(false);
        detailCard.PerformLayout();
        fieldsScroll.ResumeLayout(false);
        fieldsScroll.PerformLayout();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)duration).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel detailCard;
    private DataGridView grid;
    private FlowLayoutPanel pager;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colTitle;
    private DataGridViewTextBoxColumn colGenre;
    private DataGridViewTextBoxColumn colMinutes;
    private DataGridViewTextBoxColumn colAge;
    private DataGridViewTextBoxColumn colDistributor;
    private DataGridViewTextBoxColumn colLicense;
    private DataGridViewTextBoxColumn colLicenseStatus;
    private DataGridViewTextBoxColumn colRelease;
    private DataGridViewTextBoxColumn colShowtimes;
    private Button next;
    private Label pageLabel;
    private Button prev;
    private TextBox search;
    private ComboBox filter;
    private Button add;
    private Panel fieldsScroll;
    private Label detailTitle;
    private TableLayoutPanel fields;
    private Label lblTitle;
    private TextBox title;
    private Label errTitle;
    private Label lblGenre;
    private TextBox genre;
    private Panel genreField;
    private Button openGenres;
    private Label errGenre;
    private Label lblDuration;
    private NumericUpDown duration;
    private Label lblAgeRating;
    private ComboBox ageRating;
    private Label lblReleaseDate;
    private DateTimePicker releaseDate;
    private Label errReleaseDate;
    private Label lblPosterUrl;
    private TextBox posterUrl;
    private Label errPosterUrl;
    private Label lblTrailerUrl;
    private TextBox trailerUrl;
    private Label errTrailerUrl;
    private Label lblCastText;
    private TextBox castText;
    private Label lblSynopsis;
    private TextBox synopsis;
    private Label licenseSection;
    private Label lblDistributor;
    private ComboBox distributor;
    private Label lblContractNumber;
    private TextBox contractNumber;
    private Label lblLicenseStart;
    private DateTimePicker licenseStart;
    private Label lblLicenseEnd;
    private DateTimePicker licenseEnd;
    private Label errLicenseDates;
    private Label lblLicenseStatus;
    private ComboBox licenseStatus;
    private Label licenseInfo;
    private Button save;
    private Button toggleStopped;
    private Button deleteMovie;
    private Button createMovie;
}
