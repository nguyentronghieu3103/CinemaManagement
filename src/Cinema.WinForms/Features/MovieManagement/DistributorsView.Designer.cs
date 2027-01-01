namespace Cinema.WinForms.Features.MovieManagement;

partial class DistributorsView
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
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle4 = new DataGridViewCellStyle();
        listCard = new Panel();
        grid = new DataGridView();
        colName = new DataGridViewTextBoxColumn();
        colContact = new DataGridViewTextBoxColumn();
        colPhone = new DataGridViewTextBoxColumn();
        colEmail = new DataGridViewTextBoxColumn();
        colMovies = new DataGridViewTextBoxColumn();
        colApproved = new DataGridViewTextBoxColumn();
        colLatest = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        search = new TextBox();
        add = new Button();
        splitter = new Splitter();
        detailCard = new Panel();
        detailTitle = new Label();
        movies = new DataGridView();
        colMoviesTitle = new DataGridViewTextBoxColumn();
        colMoviesLicense = new DataGridViewTextBoxColumn();
        colMoviesPeriod = new DataGridViewTextBoxColumn();
        fields = new TableLayoutPanel();
        lblName = new Label();
        name = new TextBox();
        errName = new Label();
        lblContact = new Label();
        contact = new TextBox();
        lblPhone = new Label();
        phone = new TextBox();
        errPhone = new Label();
        lblEmail = new Label();
        email = new TextBox();
        errEmail = new Label();
        lblNote = new Label();
        note = new TextBox();
        actions = new TableLayoutPanel();
        save = new Button();
        delete = new Button();
        lblMoviesSection = new Label();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        toolbar.SuspendLayout();
        detailCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)movies).BeginInit();
        fields.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(listCard);
        Body.Controls.Add(splitter);
        Body.Controls.Add(detailCard);
        Body.Size = new Size(1232, 603);
        // 
        // listCard
        // 
        listCard.BackColor = Color.White;
        listCard.Controls.Add(grid);
        listCard.Controls.Add(toolbar);
        listCard.Dock = DockStyle.Fill;
        listCard.Location = new Point(0, 0);
        listCard.Name = "listCard";
        listCard.Padding = new Padding(18, 16, 18, 16);
        listCard.Size = new Size(760, 603);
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colName, colContact, colPhone, colEmail, colMovies, colApproved, colLatest });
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
        grid.Size = new Size(724, 523);
        grid.TabIndex = 0;
        // 
        // colName
        // 
        colName.FillWeight = 150F;
        colName.HeaderText = "Nhà phát hành";
        colName.MinimumWidth = 6;
        colName.Name = "colName";
        colName.ReadOnly = true;
        // 
        // colContact
        // 
        colContact.HeaderText = "Người liên hệ";
        colContact.MinimumWidth = 6;
        colContact.Name = "colContact";
        colContact.ReadOnly = true;
        // 
        // colPhone
        // 
        colPhone.FillWeight = 70F;
        colPhone.HeaderText = "Điện thoại";
        colPhone.MinimumWidth = 6;
        colPhone.Name = "colPhone";
        colPhone.ReadOnly = true;
        // 
        // colEmail
        // 
        colEmail.FillWeight = 120F;
        colEmail.HeaderText = "Email";
        colEmail.MinimumWidth = 6;
        colEmail.Name = "colEmail";
        colEmail.ReadOnly = true;
        // 
        // colMovies
        // 
        colMovies.FillWeight = 45F;
        colMovies.HeaderText = "Số phim";
        colMovies.MinimumWidth = 6;
        colMovies.Name = "colMovies";
        colMovies.ReadOnly = true;
        // 
        // colApproved
        // 
        colApproved.FillWeight = 60F;
        colApproved.HeaderText = "Đang chiếu được";
        colApproved.MinimumWidth = 6;
        colApproved.Name = "colApproved";
        colApproved.ReadOnly = true;
        // 
        // colLatest
        // 
        colLatest.FillWeight = 75F;
        colLatest.HeaderText = "Bản quyền xa nhất";
        colLatest.MinimumWidth = 6;
        colLatest.Name = "colLatest";
        colLatest.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(search);
        toolbar.Controls.Add(add);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(724, 48);
        toolbar.TabIndex = 1;
        toolbar.WrapContents = false;
        // 
        // search
        // 
        search.Font = new Font("Segoe UI", 9.5F);
        search.Location = new Point(0, 4);
        search.Margin = new Padding(0, 4, 8, 0);
        search.MaxLength = 100;
        search.Name = "search";
        search.PlaceholderText = "Tìm nhà phát hành, người liên hệ…";
        search.Size = new Size(260, 29);
        search.TabIndex = 0;
        // 
        // add
        // 
        add.BackColor = Color.FromArgb(37, 99, 235);
        add.Cursor = Cursors.Hand;
        add.FlatAppearance.BorderSize = 0;
        add.FlatStyle = FlatStyle.Flat;
        add.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        add.ForeColor = Color.White;
        add.Location = new Point(268, 0);
        add.Margin = new Padding(0, 0, 8, 0);
        add.Name = "add";
        add.Size = new Size(180, 36);
        add.TabIndex = 1;
        add.Text = "+ Thêm nhà phát hành";
        add.UseVisualStyleBackColor = false;
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(760, 0);
        splitter.MinExtra = 360;
        splitter.MinSize = 300;
        splitter.Name = "splitter";
        splitter.Size = new Size(12, 603);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // detailCard
        // 
        detailCard.BackColor = Color.White;
        detailCard.Controls.Add(detailTitle);
        detailCard.Controls.Add(movies);
        detailCard.Controls.Add(fields);
        detailCard.Dock = DockStyle.Right;
        detailCard.Location = new Point(772, 0);
        detailCard.Name = "detailCard";
        detailCard.Padding = new Padding(18, 50, 18, 16);
        detailCard.Size = new Size(460, 603);
        detailCard.TabIndex = 2;
        // 
        // detailTitle
        // 
        detailTitle.AutoSize = true;
        detailTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        detailTitle.ForeColor = Color.FromArgb(15, 23, 42);
        detailTitle.Location = new Point(18, 18);
        detailTitle.Name = "detailTitle";
        detailTitle.Size = new Size(206, 23);
        detailTitle.TabIndex = 0;
        detailTitle.Text = "THÊM NHÀ PHÁT HÀNH";
        detailTitle.UseMnemonic = false;
        // 
        // movies
        // 
        movies.AllowUserToAddRows = false;
        movies.AllowUserToResizeRows = false;
        movies.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        movies.BackgroundColor = Color.White;
        movies.BorderStyle = BorderStyle.None;
        movies.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        movies.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle3.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle3.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle3.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle3.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle3.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle3.WrapMode = DataGridViewTriState.True;
        movies.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
        movies.ColumnHeadersHeight = 38;
        movies.Columns.AddRange(new DataGridViewColumn[] { colMoviesTitle, colMoviesLicense, colMoviesPeriod });
        dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle4.BackColor = Color.White;
        dataGridViewCellStyle4.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle4.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle4.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle4.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle4.WrapMode = DataGridViewTriState.False;
        movies.DefaultCellStyle = dataGridViewCellStyle4;
        movies.Dock = DockStyle.Fill;
        movies.EnableHeadersVisualStyles = false;
        movies.Font = new Font("Segoe UI", 9.5F);
        movies.GridColor = Color.FromArgb(226, 232, 240);
        movies.Location = new Point(18, 553);
        movies.MultiSelect = false;
        movies.Name = "movies";
        movies.ReadOnly = true;
        movies.RowHeadersVisible = false;
        movies.RowHeadersWidth = 51;
        movies.RowTemplate.Height = 34;
        movies.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        movies.Size = new Size(424, 34);
        movies.TabIndex = 1;
        // 
        // colMoviesTitle
        // 
        colMoviesTitle.FillWeight = 150F;
        colMoviesTitle.HeaderText = "Phim";
        colMoviesTitle.MinimumWidth = 6;
        colMoviesTitle.Name = "colMoviesTitle";
        colMoviesTitle.ReadOnly = true;
        // 
        // colMoviesLicense
        // 
        colMoviesLicense.FillWeight = 80F;
        colMoviesLicense.HeaderText = "Cấp phép";
        colMoviesLicense.MinimumWidth = 6;
        colMoviesLicense.Name = "colMoviesLicense";
        colMoviesLicense.ReadOnly = true;
        // 
        // colMoviesPeriod
        // 
        colMoviesPeriod.FillWeight = 120F;
        colMoviesPeriod.HeaderText = "Bản quyền";
        colMoviesPeriod.MinimumWidth = 6;
        colMoviesPeriod.Name = "colMoviesPeriod";
        colMoviesPeriod.ReadOnly = true;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblName, 0, 0);
        fields.Controls.Add(name, 0, 1);
        fields.Controls.Add(errName, 0, 2);
        fields.Controls.Add(lblContact, 0, 3);
        fields.Controls.Add(contact, 0, 4);
        fields.Controls.Add(lblPhone, 0, 5);
        fields.Controls.Add(phone, 0, 6);
        fields.Controls.Add(errPhone, 0, 7);
        fields.Controls.Add(lblEmail, 0, 8);
        fields.Controls.Add(email, 0, 9);
        fields.Controls.Add(errEmail, 0, 10);
        fields.Controls.Add(lblNote, 0, 11);
        fields.Controls.Add(note, 0, 12);
        fields.Controls.Add(actions, 0, 13);
        fields.Controls.Add(lblMoviesSection, 0, 14);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(18, 50);
        fields.Name = "fields";
        fields.RowCount = 15;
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
        fields.Size = new Size(424, 503);
        fields.TabIndex = 2;
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Font = new Font("Segoe UI", 8.5F);
        lblName.ForeColor = Color.FromArgb(100, 116, 139);
        lblName.Location = new Point(0, 8);
        lblName.Margin = new Padding(0, 8, 0, 2);
        lblName.Name = "lblName";
        lblName.Size = new Size(140, 20);
        lblName.TabIndex = 0;
        lblName.Text = "Tên nhà phát hành *";
        lblName.UseMnemonic = false;
        // 
        // name
        // 
        name.Dock = DockStyle.Top;
        name.Font = new Font("Segoe UI", 9.5F);
        name.Location = new Point(0, 30);
        name.Margin = new Padding(0, 0, 0, 2);
        name.MaxLength = 160;
        name.Name = "name";
        name.Size = new Size(424, 29);
        name.TabIndex = 1;
        // 
        // errName
        // 
        errName.AutoSize = true;
        errName.Font = new Font("Segoe UI", 8.5F);
        errName.ForeColor = Color.FromArgb(220, 38, 38);
        errName.Location = new Point(0, 61);
        errName.Margin = new Padding(0, 0, 0, 4);
        errName.Name = "errName";
        errName.Size = new Size(0, 20);
        errName.TabIndex = 2;
        errName.UseMnemonic = false;
        errName.Visible = false;
        // 
        // lblContact
        // 
        lblContact.AutoSize = true;
        lblContact.Font = new Font("Segoe UI", 8.5F);
        lblContact.ForeColor = Color.FromArgb(100, 116, 139);
        lblContact.Location = new Point(0, 93);
        lblContact.Margin = new Padding(0, 8, 0, 2);
        lblContact.Name = "lblContact";
        lblContact.Size = new Size(99, 20);
        lblContact.TabIndex = 3;
        lblContact.Text = "Người liên hệ";
        lblContact.UseMnemonic = false;
        // 
        // contact
        // 
        contact.Dock = DockStyle.Top;
        contact.Font = new Font("Segoe UI", 9.5F);
        contact.Location = new Point(0, 115);
        contact.Margin = new Padding(0, 0, 0, 2);
        contact.MaxLength = 120;
        contact.Name = "contact";
        contact.Size = new Size(424, 29);
        contact.TabIndex = 4;
        // 
        // lblPhone
        // 
        lblPhone.AutoSize = true;
        lblPhone.Font = new Font("Segoe UI", 8.5F);
        lblPhone.ForeColor = Color.FromArgb(100, 116, 139);
        lblPhone.Location = new Point(0, 154);
        lblPhone.Margin = new Padding(0, 8, 0, 2);
        lblPhone.Name = "lblPhone";
        lblPhone.Size = new Size(78, 20);
        lblPhone.TabIndex = 5;
        lblPhone.Text = "Điện thoại";
        lblPhone.UseMnemonic = false;
        // 
        // phone
        // 
        phone.Dock = DockStyle.Top;
        phone.Font = new Font("Segoe UI", 9.5F);
        phone.Location = new Point(0, 176);
        phone.Margin = new Padding(0, 0, 0, 2);
        phone.MaxLength = 10;
        phone.Name = "phone";
        phone.PlaceholderText = "10 chữ số, bắt đầu bằng 0";
        phone.Size = new Size(424, 29);
        phone.TabIndex = 6;
        // 
        // errPhone
        // 
        errPhone.AutoSize = true;
        errPhone.Font = new Font("Segoe UI", 8.5F);
        errPhone.ForeColor = Color.FromArgb(220, 38, 38);
        errPhone.Location = new Point(0, 207);
        errPhone.Margin = new Padding(0, 0, 0, 4);
        errPhone.Name = "errPhone";
        errPhone.Size = new Size(0, 20);
        errPhone.TabIndex = 7;
        errPhone.UseMnemonic = false;
        errPhone.Visible = false;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Font = new Font("Segoe UI", 8.5F);
        lblEmail.ForeColor = Color.FromArgb(100, 116, 139);
        lblEmail.Location = new Point(0, 239);
        lblEmail.Margin = new Padding(0, 8, 0, 2);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(46, 20);
        lblEmail.TabIndex = 8;
        lblEmail.Text = "Email";
        lblEmail.UseMnemonic = false;
        // 
        // email
        // 
        email.Dock = DockStyle.Top;
        email.Font = new Font("Segoe UI", 9.5F);
        email.Location = new Point(0, 261);
        email.Margin = new Padding(0, 0, 0, 2);
        email.MaxLength = 254;
        email.Name = "email";
        email.Size = new Size(424, 29);
        email.TabIndex = 9;
        // 
        // errEmail
        // 
        errEmail.AutoSize = true;
        errEmail.Font = new Font("Segoe UI", 8.5F);
        errEmail.ForeColor = Color.FromArgb(220, 38, 38);
        errEmail.Location = new Point(0, 292);
        errEmail.Margin = new Padding(0, 0, 0, 4);
        errEmail.Name = "errEmail";
        errEmail.Size = new Size(0, 20);
        errEmail.TabIndex = 10;
        errEmail.UseMnemonic = false;
        errEmail.Visible = false;
        // 
        // lblNote
        // 
        lblNote.AutoSize = true;
        lblNote.Font = new Font("Segoe UI", 8.5F);
        lblNote.ForeColor = Color.FromArgb(100, 116, 139);
        lblNote.Location = new Point(0, 324);
        lblNote.Margin = new Padding(0, 8, 0, 2);
        lblNote.Name = "lblNote";
        lblNote.Size = new Size(127, 20);
        lblNote.TabIndex = 11;
        lblNote.Text = "Ghi chú hợp đồng";
        lblNote.UseMnemonic = false;
        // 
        // note
        // 
        note.Dock = DockStyle.Top;
        note.Location = new Point(0, 346);
        note.Margin = new Padding(0, 0, 0, 2);
        note.MaxLength = 500;
        note.Multiline = true;
        note.Name = "note";
        note.ScrollBars = ScrollBars.Vertical;
        note.Size = new Size(424, 56);
        note.TabIndex = 12;
        // 
        // actions
        // 
        actions.ColumnCount = 2;
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        actions.Controls.Add(save, 0, 0);
        actions.Controls.Add(delete, 1, 0);
        actions.Dock = DockStyle.Top;
        actions.Location = new Point(3, 407);
        actions.Name = "actions";
        actions.Padding = new Padding(0, 10, 0, 0);
        actions.RowCount = 1;
        actions.RowStyles.Add(new RowStyle());
        actions.Size = new Size(418, 50);
        actions.TabIndex = 13;
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(22, 163, 74);
        save.Cursor = Cursors.Hand;
        save.Dock = DockStyle.Fill;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(3, 13);
        save.Name = "save";
        save.Size = new Size(244, 36);
        save.TabIndex = 0;
        save.Text = "LƯU (F2)";
        save.UseVisualStyleBackColor = false;
        // 
        // delete
        // 
        delete.BackColor = Color.White;
        delete.Cursor = Cursors.Hand;
        delete.Dock = DockStyle.Fill;
        delete.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        delete.FlatStyle = FlatStyle.Flat;
        delete.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        delete.ForeColor = Color.FromArgb(220, 38, 38);
        delete.Location = new Point(253, 13);
        delete.Name = "delete";
        delete.Size = new Size(162, 36);
        delete.TabIndex = 1;
        delete.Text = "Xóa nhà phát hành";
        delete.UseVisualStyleBackColor = false;
        // 
        // lblMoviesSection
        // 
        lblMoviesSection.AutoSize = true;
        lblMoviesSection.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblMoviesSection.ForeColor = Color.FromArgb(15, 23, 42);
        lblMoviesSection.Location = new Point(0, 478);
        lblMoviesSection.Margin = new Padding(0, 18, 0, 2);
        lblMoviesSection.Name = "lblMoviesSection";
        lblMoviesSection.Size = new Size(242, 23);
        lblMoviesSection.TabIndex = 14;
        lblMoviesSection.Text = "PHIM CỦA NHÀ PHÁT HÀNH";
        lblMoviesSection.UseMnemonic = false;
        // 
        // DistributorsView
        // 
        Name = "DistributorsView";
        PageTitle = "Nhà phát hành";
        Size = new Size(1232, 651);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        detailCard.ResumeLayout(false);
        detailCard.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)movies).EndInit();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        actions.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel detailCard;
    private DataGridView grid;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colName;
    private DataGridViewTextBoxColumn colContact;
    private DataGridViewTextBoxColumn colPhone;
    private DataGridViewTextBoxColumn colEmail;
    private DataGridViewTextBoxColumn colMovies;
    private DataGridViewTextBoxColumn colApproved;
    private DataGridViewTextBoxColumn colLatest;
    private TextBox search;
    private Button add;
    private Label detailTitle;
    private DataGridView movies;
    private TableLayoutPanel fields;
    private DataGridViewTextBoxColumn colMoviesTitle;
    private DataGridViewTextBoxColumn colMoviesLicense;
    private DataGridViewTextBoxColumn colMoviesPeriod;
    private Label lblName;
    private TextBox name;
    private Label errName;
    private Label lblContact;
    private TextBox contact;
    private Label lblPhone;
    private TextBox phone;
    private Label errPhone;
    private Label lblEmail;
    private TextBox email;
    private Label errEmail;
    private Label lblNote;
    private TextBox note;
    private TableLayoutPanel actions;
    private Label lblMoviesSection;
    private Button save;
    private Button delete;
}
