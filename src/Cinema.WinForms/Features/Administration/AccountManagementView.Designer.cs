namespace Cinema.WinForms.Features.Administration;

partial class AccountManagementView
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
        colLogin = new DataGridViewTextBoxColumn();
        colName = new DataGridViewTextBoxColumn();
        colRole = new DataGridViewTextBoxColumn();
        colEmail = new DataGridViewTextBoxColumn();
        colStatus = new DataGridViewTextBoxColumn();
        pager = new FlowLayoutPanel();
        next = new Button();
        pageLabel = new Label();
        prev = new Button();
        toolbar = new FlowLayoutPanel();
        search = new TextBox();
        roleFilter = new ComboBox();
        statusFilter = new ComboBox();
        add = new Button();
        splitter = new Splitter();
        detailCard = new Panel();
        detailTitle = new Label();
        save = new Button();
        actions = new FlowLayoutPanel();
        resetPassword = new Button();
        toggleStatus = new Button();
        deleteAccount = new Button();
        fields = new TableLayoutPanel();
        lblLogin = new Label();
        login = new TextBox();
        errLogin = new Label();
        lblDisplayName = new Label();
        displayName = new TextBox();
        errDisplayName = new Label();
        lblEmail = new Label();
        email = new TextBox();
        errEmail = new Label();
        lblPhone = new Label();
        phone = new TextBox();
        errPhone = new Label();
        employeeCodeLabel = new Label();
        employeeCode = new TextBox();
        roleLabel = new Label();
        role = new ComboBox();
        customerNote = new Label();
        initialPasswordLabel = new Label();
        initialPasswordHost = new Panel();
        initialPassword = new TextBox();
        showInitialPassword = new CheckBox();
        errInitialPassword = new Label();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pager.SuspendLayout();
        toolbar.SuspendLayout();
        detailCard.SuspendLayout();
        actions.SuspendLayout();
        fields.SuspendLayout();
        initialPasswordHost.SuspendLayout();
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
        listCard.Controls.Add(pager);
        listCard.Controls.Add(toolbar);
        listCard.Dock = DockStyle.Fill;
        listCard.Location = new Point(0, 0);
        listCard.Name = "listCard";
        listCard.Padding = new Padding(18, 16, 18, 16);
        listCard.Size = new Size(860, 603);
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colLogin, colName, colRole, colEmail, colStatus });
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
        grid.Size = new Size(824, 479);
        grid.TabIndex = 0;
        // 
        // colLogin
        // 
        colLogin.FillWeight = 90F;
        colLogin.HeaderText = "Tên đăng nhập";
        colLogin.MinimumWidth = 6;
        colLogin.Name = "colLogin";
        colLogin.ReadOnly = true;
        // 
        // colName
        // 
        colName.FillWeight = 120F;
        colName.HeaderText = "Họ tên";
        colName.MinimumWidth = 6;
        colName.Name = "colName";
        colName.ReadOnly = true;
        // 
        // colRole
        // 
        colRole.FillWeight = 70F;
        colRole.HeaderText = "Vai trò";
        colRole.MinimumWidth = 6;
        colRole.Name = "colRole";
        colRole.ReadOnly = true;
        // 
        // colEmail
        // 
        colEmail.FillWeight = 120F;
        colEmail.HeaderText = "Email";
        colEmail.MinimumWidth = 6;
        colEmail.Name = "colEmail";
        colEmail.ReadOnly = true;
        // 
        // colStatus
        // 
        colStatus.FillWeight = 80F;
        colStatus.HeaderText = "Trạng thái";
        colStatus.MinimumWidth = 6;
        colStatus.Name = "colStatus";
        colStatus.ReadOnly = true;
        // 
        // pager
        // 
        pager.Controls.Add(next);
        pager.Controls.Add(pageLabel);
        pager.Controls.Add(prev);
        pager.Dock = DockStyle.Bottom;
        pager.FlowDirection = FlowDirection.RightToLeft;
        pager.Location = new Point(18, 543);
        pager.Name = "pager";
        pager.Padding = new Padding(0, 6, 0, 0);
        pager.Size = new Size(824, 44);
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
        next.Location = new Point(776, 6);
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
        pageLabel.Location = new Point(768, 16);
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
        prev.Location = new Point(712, 6);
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
        toolbar.Controls.Add(roleFilter);
        toolbar.Controls.Add(statusFilter);
        toolbar.Controls.Add(add);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(824, 48);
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
        search.PlaceholderText = "Tìm tên, tài khoản, email…";
        search.Size = new Size(230, 29);
        search.TabIndex = 0;
        // 
        // roleFilter
        // 
        roleFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        roleFilter.Font = new Font("Segoe UI", 9.5F);
        roleFilter.Items.AddRange(new object[] { "Mọi vai trò", "Admin", "Quản lý", "Nhân viên", "Khách hàng" });
        roleFilter.Location = new Point(238, 4);
        roleFilter.Margin = new Padding(0, 4, 8, 0);
        roleFilter.Name = "roleFilter";
        roleFilter.Size = new Size(145, 29);
        roleFilter.TabIndex = 1;
        // 
        // statusFilter
        // 
        statusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        statusFilter.Font = new Font("Segoe UI", 9.5F);
        statusFilter.Items.AddRange(new object[] { "Mọi trạng thái", "Đang hoạt động", "Đã khóa" });
        statusFilter.Location = new Point(391, 4);
        statusFilter.Margin = new Padding(0, 4, 8, 0);
        statusFilter.Name = "statusFilter";
        statusFilter.Size = new Size(150, 29);
        statusFilter.TabIndex = 2;
        // 
        // add
        // 
        add.BackColor = Color.FromArgb(37, 99, 235);
        add.Cursor = Cursors.Hand;
        add.FlatAppearance.BorderSize = 0;
        add.FlatStyle = FlatStyle.Flat;
        add.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        add.ForeColor = Color.White;
        add.Location = new Point(549, 0);
        add.Margin = new Padding(0, 0, 8, 0);
        add.Name = "add";
        add.Size = new Size(150, 36);
        add.TabIndex = 3;
        add.Text = "+ Thêm tài khoản";
        add.UseVisualStyleBackColor = false;
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(860, 0);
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
        detailCard.Controls.Add(save);
        detailCard.Controls.Add(actions);
        detailCard.Controls.Add(fields);
        detailCard.Dock = DockStyle.Right;
        detailCard.Location = new Point(872, 0);
        detailCard.Name = "detailCard";
        detailCard.Padding = new Padding(18, 50, 18, 16);
        detailCard.Size = new Size(360, 603);
        detailCard.TabIndex = 2;
        // 
        // detailTitle
        // 
        detailTitle.AutoSize = true;
        detailTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        detailTitle.ForeColor = Color.FromArgb(15, 23, 42);
        detailTitle.Location = new Point(18, 18);
        detailTitle.Name = "detailTitle";
        detailTitle.Size = new Size(156, 23);
        detailTitle.TabIndex = 0;
        detailTitle.Text = "THÊM TÀI KHOẢN";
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
        save.Location = new Point(18, 545);
        save.Name = "save";
        save.Size = new Size(324, 42);
        save.TabIndex = 1;
        save.Text = "TẠO TÀI KHOẢN (F2)";
        save.UseVisualStyleBackColor = false;
        // 
        // actions
        // 
        actions.Controls.Add(resetPassword);
        actions.Controls.Add(toggleStatus);
        actions.Controls.Add(deleteAccount);
        actions.Dock = DockStyle.Top;
        actions.Location = new Point(18, 669);
        actions.Name = "actions";
        actions.Padding = new Padding(0, 12, 0, 0);
        actions.Size = new Size(324, 52);
        actions.TabIndex = 2;
        actions.WrapContents = false;
        // 
        // resetPassword
        // 
        resetPassword.BackColor = Color.White;
        resetPassword.Cursor = Cursors.Hand;
        resetPassword.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        resetPassword.FlatStyle = FlatStyle.Flat;
        resetPassword.Font = new Font("Segoe UI", 9F);
        resetPassword.ForeColor = Color.FromArgb(15, 23, 42);
        resetPassword.Location = new Point(0, 12);
        resetPassword.Margin = new Padding(0, 0, 8, 0);
        resetPassword.Name = "resetPassword";
        resetPassword.Size = new Size(102, 36);
        resetPassword.TabIndex = 0;
        resetPassword.Text = "Đặt lại MK";
        resetPassword.UseVisualStyleBackColor = false;
        // 
        // toggleStatus
        // 
        toggleStatus.BackColor = Color.White;
        toggleStatus.Cursor = Cursors.Hand;
        toggleStatus.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        toggleStatus.FlatStyle = FlatStyle.Flat;
        toggleStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        toggleStatus.ForeColor = Color.FromArgb(220, 38, 38);
        toggleStatus.Location = new Point(110, 12);
        toggleStatus.Margin = new Padding(0, 0, 8, 0);
        toggleStatus.Name = "toggleStatus";
        toggleStatus.Size = new Size(92, 36);
        toggleStatus.TabIndex = 1;
        toggleStatus.Text = "Khóa";
        toggleStatus.UseVisualStyleBackColor = false;
        // 
        // deleteAccount
        // 
        deleteAccount.BackColor = Color.White;
        deleteAccount.Cursor = Cursors.Hand;
        deleteAccount.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        deleteAccount.FlatStyle = FlatStyle.Flat;
        deleteAccount.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        deleteAccount.ForeColor = Color.FromArgb(220, 38, 38);
        deleteAccount.Location = new Point(210, 12);
        deleteAccount.Margin = new Padding(0, 0, 8, 0);
        deleteAccount.Name = "deleteAccount";
        deleteAccount.Size = new Size(78, 36);
        deleteAccount.TabIndex = 2;
        deleteAccount.Text = "Xóa";
        deleteAccount.UseVisualStyleBackColor = false;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblLogin, 0, 0);
        fields.Controls.Add(login, 0, 1);
        fields.Controls.Add(errLogin, 0, 2);
        fields.Controls.Add(lblDisplayName, 0, 3);
        fields.Controls.Add(displayName, 0, 4);
        fields.Controls.Add(errDisplayName, 0, 5);
        fields.Controls.Add(lblEmail, 0, 6);
        fields.Controls.Add(email, 0, 7);
        fields.Controls.Add(errEmail, 0, 8);
        fields.Controls.Add(lblPhone, 0, 9);
        fields.Controls.Add(phone, 0, 10);
        fields.Controls.Add(errPhone, 0, 11);
        fields.Controls.Add(employeeCodeLabel, 0, 12);
        fields.Controls.Add(employeeCode, 0, 13);
        fields.Controls.Add(roleLabel, 0, 14);
        fields.Controls.Add(role, 0, 15);
        fields.Controls.Add(customerNote, 0, 16);
        fields.Controls.Add(initialPasswordLabel, 0, 17);
        fields.Controls.Add(initialPasswordHost, 0, 18);
        fields.Controls.Add(errInitialPassword, 0, 19);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(18, 50);
        fields.Name = "fields";
        fields.RowCount = 20;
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
        fields.Size = new Size(324, 619);
        fields.TabIndex = 3;
        // 
        // lblLogin
        // 
        lblLogin.AutoSize = true;
        lblLogin.Font = new Font("Segoe UI", 8.5F);
        lblLogin.ForeColor = Color.FromArgb(100, 116, 139);
        lblLogin.Location = new Point(0, 8);
        lblLogin.Margin = new Padding(0, 8, 0, 2);
        lblLogin.Name = "lblLogin";
        lblLogin.Size = new Size(117, 20);
        lblLogin.TabIndex = 0;
        lblLogin.Text = "Tên đăng nhập *";
        lblLogin.UseMnemonic = false;
        // 
        // login
        // 
        login.BackColor = Color.White;
        login.Dock = DockStyle.Top;
        login.Font = new Font("Segoe UI", 9.5F);
        login.Location = new Point(0, 30);
        login.Margin = new Padding(0, 0, 0, 2);
        login.MaxLength = 250;
        login.Name = "login";
        login.PlaceholderText = "Ví dụ: nguyen.an";
        login.Size = new Size(324, 29);
        login.TabIndex = 1;
        // 
        // errLogin
        // 
        errLogin.AutoSize = true;
        errLogin.Font = new Font("Segoe UI", 8.5F);
        errLogin.ForeColor = Color.FromArgb(220, 38, 38);
        errLogin.Location = new Point(0, 61);
        errLogin.Margin = new Padding(0, 0, 0, 4);
        errLogin.MaximumSize = new Size(300, 0);
        errLogin.Name = "errLogin";
        errLogin.Size = new Size(0, 20);
        errLogin.TabIndex = 2;
        errLogin.UseMnemonic = false;
        errLogin.Visible = false;
        // 
        // lblDisplayName
        // 
        lblDisplayName.AutoSize = true;
        lblDisplayName.Font = new Font("Segoe UI", 8.5F);
        lblDisplayName.ForeColor = Color.FromArgb(100, 116, 139);
        lblDisplayName.Location = new Point(0, 93);
        lblDisplayName.Margin = new Padding(0, 8, 0, 2);
        lblDisplayName.Name = "lblDisplayName";
        lblDisplayName.Size = new Size(64, 20);
        lblDisplayName.TabIndex = 3;
        lblDisplayName.Text = "Họ tên *";
        lblDisplayName.UseMnemonic = false;
        // 
        // displayName
        // 
        displayName.Dock = DockStyle.Top;
        displayName.Font = new Font("Segoe UI", 9.5F);
        displayName.Location = new Point(0, 115);
        displayName.Margin = new Padding(0, 0, 0, 2);
        displayName.MaxLength = 120;
        displayName.Name = "displayName";
        displayName.Size = new Size(324, 29);
        displayName.TabIndex = 4;
        // 
        // errDisplayName
        // 
        errDisplayName.AutoSize = true;
        errDisplayName.Font = new Font("Segoe UI", 8.5F);
        errDisplayName.ForeColor = Color.FromArgb(220, 38, 38);
        errDisplayName.Location = new Point(0, 146);
        errDisplayName.Margin = new Padding(0, 0, 0, 4);
        errDisplayName.Name = "errDisplayName";
        errDisplayName.Size = new Size(0, 20);
        errDisplayName.TabIndex = 5;
        errDisplayName.UseMnemonic = false;
        errDisplayName.Visible = false;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Font = new Font("Segoe UI", 8.5F);
        lblEmail.ForeColor = Color.FromArgb(100, 116, 139);
        lblEmail.Location = new Point(0, 178);
        lblEmail.Margin = new Padding(0, 8, 0, 2);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(56, 20);
        lblEmail.TabIndex = 6;
        lblEmail.Text = "Email *";
        lblEmail.UseMnemonic = false;
        // 
        // email
        // 
        email.Dock = DockStyle.Top;
        email.Font = new Font("Segoe UI", 9.5F);
        email.Location = new Point(0, 200);
        email.Margin = new Padding(0, 0, 0, 2);
        email.MaxLength = 254;
        email.Name = "email";
        email.Size = new Size(324, 29);
        email.TabIndex = 7;
        // 
        // errEmail
        // 
        errEmail.AutoSize = true;
        errEmail.Font = new Font("Segoe UI", 8.5F);
        errEmail.ForeColor = Color.FromArgb(220, 38, 38);
        errEmail.Location = new Point(0, 231);
        errEmail.Margin = new Padding(0, 0, 0, 4);
        errEmail.Name = "errEmail";
        errEmail.Size = new Size(0, 20);
        errEmail.TabIndex = 8;
        errEmail.UseMnemonic = false;
        errEmail.Visible = false;
        // 
        // lblPhone
        // 
        lblPhone.AutoSize = true;
        lblPhone.Font = new Font("Segoe UI", 8.5F);
        lblPhone.ForeColor = Color.FromArgb(100, 116, 139);
        lblPhone.Location = new Point(0, 263);
        lblPhone.Margin = new Padding(0, 8, 0, 2);
        lblPhone.Name = "lblPhone";
        lblPhone.Size = new Size(97, 20);
        lblPhone.TabIndex = 9;
        lblPhone.Text = "Số điện thoại";
        lblPhone.UseMnemonic = false;
        // 
        // phone
        // 
        phone.Dock = DockStyle.Top;
        phone.Font = new Font("Segoe UI", 9.5F);
        phone.Location = new Point(0, 285);
        phone.Margin = new Padding(0, 0, 0, 2);
        phone.MaxLength = 10;
        phone.Name = "phone";
        phone.PlaceholderText = "10 chữ số, bắt đầu bằng 0";
        phone.Size = new Size(324, 29);
        phone.TabIndex = 10;
        // 
        // errPhone
        // 
        errPhone.AutoSize = true;
        errPhone.Font = new Font("Segoe UI", 8.5F);
        errPhone.ForeColor = Color.FromArgb(220, 38, 38);
        errPhone.Location = new Point(0, 316);
        errPhone.Margin = new Padding(0, 0, 0, 4);
        errPhone.MaximumSize = new Size(300, 0);
        errPhone.Name = "errPhone";
        errPhone.Size = new Size(0, 20);
        errPhone.TabIndex = 11;
        errPhone.UseMnemonic = false;
        errPhone.Visible = false;
        // 
        // employeeCodeLabel
        // 
        employeeCodeLabel.AutoSize = true;
        employeeCodeLabel.Font = new Font("Segoe UI", 8.5F);
        employeeCodeLabel.ForeColor = Color.FromArgb(100, 116, 139);
        employeeCodeLabel.Location = new Point(0, 348);
        employeeCodeLabel.Margin = new Padding(0, 8, 0, 2);
        employeeCodeLabel.Name = "employeeCodeLabel";
        employeeCodeLabel.Size = new Size(97, 20);
        employeeCodeLabel.TabIndex = 12;
        employeeCodeLabel.Text = "Mã nhân viên";
        employeeCodeLabel.UseMnemonic = false;
        // 
        // employeeCode
        // 
        employeeCode.BackColor = Color.FromArgb(241, 245, 249);
        employeeCode.Dock = DockStyle.Top;
        employeeCode.Location = new Point(0, 370);
        employeeCode.Margin = new Padding(0, 0, 0, 2);
        employeeCode.Name = "employeeCode";
        employeeCode.PlaceholderText = "Tự sinh khi lưu";
        employeeCode.ReadOnly = true;
        employeeCode.Size = new Size(324, 29);
        employeeCode.TabIndex = 13;
        employeeCode.TabStop = false;
        // 
        // roleLabel
        // 
        roleLabel.AutoSize = true;
        roleLabel.Font = new Font("Segoe UI", 8.5F);
        roleLabel.ForeColor = Color.FromArgb(100, 116, 139);
        roleLabel.Location = new Point(0, 409);
        roleLabel.Margin = new Padding(0, 8, 0, 2);
        roleLabel.Name = "roleLabel";
        roleLabel.Size = new Size(62, 20);
        roleLabel.TabIndex = 14;
        roleLabel.Text = "Vai trò *";
        roleLabel.UseMnemonic = false;
        // 
        // role
        // 
        role.Dock = DockStyle.Top;
        role.DropDownStyle = ComboBoxStyle.DropDownList;
        role.Font = new Font("Segoe UI", 9.5F);
        role.Items.AddRange(new object[] { "Nhân viên", "Quản lý", "Admin" });
        role.Location = new Point(0, 431);
        role.Margin = new Padding(0, 0, 0, 2);
        role.Name = "role";
        role.Size = new Size(324, 29);
        role.TabIndex = 15;
        // 
        // customerNote
        // 
        customerNote.AutoSize = true;
        customerNote.Font = new Font("Segoe UI", 8.5F);
        customerNote.ForeColor = Color.FromArgb(217, 119, 6);
        customerNote.Location = new Point(0, 468);
        customerNote.Margin = new Padding(0, 6, 0, 2);
        customerNote.MaximumSize = new Size(310, 0);
        customerNote.Name = "customerNote";
        customerNote.Size = new Size(297, 60);
        customerNote.TabIndex = 16;
        customerNote.Text = "Tài khoản khách hàng: sửa được họ tên, số điện thoại, email. Tên đăng nhập là số điện thoại thì tự đổi theo số mới.";
        customerNote.Visible = false;
        // 
        // initialPasswordLabel
        // 
        initialPasswordLabel.AutoSize = true;
        initialPasswordLabel.Font = new Font("Segoe UI", 8.5F);
        initialPasswordLabel.ForeColor = Color.FromArgb(100, 116, 139);
        initialPasswordLabel.Location = new Point(0, 538);
        initialPasswordLabel.Margin = new Padding(0, 8, 0, 2);
        initialPasswordLabel.Name = "initialPasswordLabel";
        initialPasswordLabel.Size = new Size(128, 20);
        initialPasswordLabel.TabIndex = 17;
        initialPasswordLabel.Text = "Mật khẩu ban đầu";
        // 
        // initialPasswordHost
        // 
        initialPasswordHost.BackColor = Color.Transparent;
        initialPasswordHost.Controls.Add(initialPassword);
        initialPasswordHost.Controls.Add(showInitialPassword);
        initialPasswordHost.Dock = DockStyle.Top;
        initialPasswordHost.Location = new Point(3, 563);
        initialPasswordHost.Name = "initialPasswordHost";
        initialPasswordHost.Size = new Size(318, 29);
        initialPasswordHost.TabIndex = 18;
        // 
        // initialPassword
        // 
        initialPassword.Dock = DockStyle.Fill;
        initialPassword.Location = new Point(0, 0);
        initialPassword.Name = "initialPassword";
        initialPassword.PasswordChar = '●';
        initialPassword.PlaceholderText = "≥ 12 ký tự, có hoa, thường, số";
        initialPassword.Size = new Size(282, 29);
        initialPassword.TabIndex = 0;
        initialPassword.UseSystemPasswordChar = true;
        // 
        // showInitialPassword
        // 
        showInitialPassword.Appearance = Appearance.Button;
        showInitialPassword.BackColor = Color.White;
        showInitialPassword.Cursor = Cursors.Hand;
        showInitialPassword.Dock = DockStyle.Right;
        showInitialPassword.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        showInitialPassword.FlatAppearance.CheckedBackColor = Color.FromArgb(219, 234, 254);
        showInitialPassword.FlatStyle = FlatStyle.Flat;
        showInitialPassword.Location = new Point(282, 0);
        showInitialPassword.Name = "showInitialPassword";
        showInitialPassword.Size = new Size(36, 29);
        showInitialPassword.TabIndex = 1;
        showInitialPassword.TabStop = false;
        showInitialPassword.Text = "👁";
        showInitialPassword.TextAlign = ContentAlignment.MiddleCenter;
        showInitialPassword.UseVisualStyleBackColor = false;
        // 
        // errInitialPassword
        // 
        errInitialPassword.AutoSize = true;
        errInitialPassword.Font = new Font("Segoe UI", 8.5F);
        errInitialPassword.ForeColor = Color.FromArgb(220, 38, 38);
        errInitialPassword.Location = new Point(0, 595);
        errInitialPassword.Margin = new Padding(0, 0, 0, 4);
        errInitialPassword.Name = "errInitialPassword";
        errInitialPassword.Size = new Size(0, 20);
        errInitialPassword.TabIndex = 19;
        errInitialPassword.UseMnemonic = false;
        errInitialPassword.Visible = false;
        // 
        // AccountManagementView
        // 
        Name = "AccountManagementView";
        PageTitle = "Quản lý tài khoản";
        Size = new Size(1232, 651);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pager.ResumeLayout(false);
        pager.PerformLayout();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        detailCard.ResumeLayout(false);
        detailCard.PerformLayout();
        actions.ResumeLayout(false);
        fields.ResumeLayout(false);
        fields.PerformLayout();
        initialPasswordHost.ResumeLayout(false);
        initialPasswordHost.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel detailCard;
    private DataGridView grid;
    private FlowLayoutPanel pager;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colLogin;
    private DataGridViewTextBoxColumn colName;
    private DataGridViewTextBoxColumn colRole;
    private DataGridViewTextBoxColumn colEmail;
    private DataGridViewTextBoxColumn colStatus;
    private Button next;
    private Label pageLabel;
    private Button prev;
    private TextBox search;
    private ComboBox roleFilter;
    private ComboBox statusFilter;
    private Button add;
    private Label detailTitle;
    private Button save;
    private FlowLayoutPanel actions;
    private TableLayoutPanel fields;
    private Button resetPassword;
    private Button toggleStatus;
    private Button deleteAccount;
    private Label lblLogin;
    private TextBox login;
    private Label errLogin;
    private Label lblDisplayName;
    private TextBox displayName;
    private Label errDisplayName;
    private Label lblEmail;
    private TextBox email;
    private Label errEmail;
    private Label lblPhone;
    private TextBox phone;
    private Label errPhone;
    private Label employeeCodeLabel;
    private TextBox employeeCode;
    private Label roleLabel;
    private ComboBox role;
    private Label customerNote;
    private Label initialPasswordLabel;
    private Panel initialPasswordHost;
    private Label errInitialPassword;
    private TextBox initialPassword;
    private CheckBox showInitialPassword;
}
