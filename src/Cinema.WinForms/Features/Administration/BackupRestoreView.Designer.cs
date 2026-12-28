namespace Cinema.WinForms.Features.Administration;

partial class BackupRestoreView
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
        colFile = new DataGridViewTextBoxColumn();
        colTime = new DataGridViewTextBoxColumn();
        colSize = new DataGridViewTextBoxColumn();
        colBy = new DataGridViewTextBoxColumn();
        colExists = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        refresh = new Button();
        refreshStatus = new Label();
        splitter = new Splitter();
        backupCard = new Panel();
        lblBackupCard = new Label();
        fields = new TableLayoutPanel();
        lblDatabase = new Label();
        database = new Label();
        lblDatabaseSize = new Label();
        databaseSize = new Label();
        lblDirectory = new Label();
        directory = new Label();
        lblSelectedSection = new Label();
        lblSelected = new Label();
        selected = new Label();
        restore = new Button();
        deleteFile = new Button();
        backup = new Button();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        toolbar.SuspendLayout();
        backupCard.SuspendLayout();
        fields.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(listCard);
        Body.Controls.Add(splitter);
        Body.Controls.Add(backupCard);
        Body.Size = new Size(1232, 573);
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
        listCard.Size = new Size(860, 573);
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colFile, colTime, colSize, colBy, colExists });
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
        grid.Size = new Size(824, 493);
        grid.TabIndex = 0;
        // 
        // colFile
        // 
        colFile.FillWeight = 170F;
        colFile.HeaderText = "Tên file";
        colFile.MinimumWidth = 6;
        colFile.Name = "colFile";
        colFile.ReadOnly = true;
        // 
        // colTime
        // 
        colTime.FillWeight = 80F;
        colTime.HeaderText = "Thời gian";
        colTime.MinimumWidth = 6;
        colTime.Name = "colTime";
        colTime.ReadOnly = true;
        // 
        // colSize
        // 
        colSize.FillWeight = 55F;
        colSize.HeaderText = "Dung lượng";
        colSize.MinimumWidth = 6;
        colSize.Name = "colSize";
        colSize.ReadOnly = true;
        // 
        // colBy
        // 
        colBy.FillWeight = 80F;
        colBy.HeaderText = "Người tạo";
        colBy.MinimumWidth = 6;
        colBy.Name = "colBy";
        colBy.ReadOnly = true;
        // 
        // colExists
        // 
        colExists.FillWeight = 50F;
        colExists.HeaderText = "File";
        colExists.MinimumWidth = 6;
        colExists.Name = "colExists";
        colExists.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(refresh);
        toolbar.Controls.Add(refreshStatus);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(824, 48);
        toolbar.TabIndex = 1;
        toolbar.WrapContents = false;
        // 
        // refresh
        // 
        refresh.BackColor = Color.White;
        refresh.Cursor = Cursors.Hand;
        refresh.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        refresh.FlatStyle = FlatStyle.Flat;
        refresh.Font = new Font("Segoe UI", 9F);
        refresh.ForeColor = Color.FromArgb(15, 23, 42);
        refresh.Location = new Point(0, 0);
        refresh.Margin = new Padding(0, 0, 8, 0);
        refresh.Name = "refresh";
        refresh.Size = new Size(95, 36);
        refresh.TabIndex = 0;
        refresh.Text = "Làm mới";
        refresh.UseVisualStyleBackColor = false;
        // 
        // refreshStatus
        // 
        refreshStatus.AutoSize = true;
        refreshStatus.Font = new Font("Segoe UI", 8.5F);
        refreshStatus.ForeColor = Color.FromArgb(100, 116, 139);
        refreshStatus.Location = new Point(111, 10);
        refreshStatus.Margin = new Padding(8, 10, 0, 0);
        refreshStatus.Name = "refreshStatus";
        refreshStatus.Size = new Size(0, 20);
        refreshStatus.TabIndex = 1;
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
        splitter.Size = new Size(12, 573);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // backupCard
        // 
        backupCard.BackColor = Color.White;
        backupCard.Controls.Add(lblBackupCard);
        backupCard.Controls.Add(fields);
        backupCard.Controls.Add(backup);
        backupCard.Dock = DockStyle.Right;
        backupCard.Location = new Point(872, 0);
        backupCard.Name = "backupCard";
        backupCard.Padding = new Padding(18, 50, 18, 16);
        backupCard.Size = new Size(360, 573);
        backupCard.TabIndex = 2;
        // 
        // lblBackupCard
        // 
        lblBackupCard.AutoSize = true;
        lblBackupCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblBackupCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblBackupCard.Location = new Point(18, 18);
        lblBackupCard.Name = "lblBackupCard";
        lblBackupCard.Size = new Size(123, 23);
        lblBackupCard.TabIndex = 0;
        lblBackupCard.Text = "SAO LƯU MỚI";
        lblBackupCard.UseMnemonic = false;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblDatabase, 0, 0);
        fields.Controls.Add(database, 0, 1);
        fields.Controls.Add(lblDatabaseSize, 0, 2);
        fields.Controls.Add(databaseSize, 0, 3);
        fields.Controls.Add(lblDirectory, 0, 4);
        fields.Controls.Add(directory, 0, 5);
        fields.Controls.Add(lblSelectedSection, 0, 6);
        fields.Controls.Add(lblSelected, 0, 7);
        fields.Controls.Add(selected, 0, 8);
        fields.Controls.Add(restore, 0, 9);
        fields.Controls.Add(deleteFile, 0, 10);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(18, 50);
        fields.Name = "fields";
        fields.RowCount = 11;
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
        fields.Size = new Size(324, 361);
        fields.TabIndex = 1;
        // 
        // lblDatabase
        // 
        lblDatabase.AutoSize = true;
        lblDatabase.Font = new Font("Segoe UI", 8.5F);
        lblDatabase.ForeColor = Color.FromArgb(100, 116, 139);
        lblDatabase.Location = new Point(0, 8);
        lblDatabase.Margin = new Padding(0, 8, 0, 2);
        lblDatabase.Name = "lblDatabase";
        lblDatabase.Size = new Size(96, 20);
        lblDatabase.TabIndex = 0;
        lblDatabase.Text = "Cơ sở dữ liệu";
        lblDatabase.UseMnemonic = false;
        // 
        // database
        // 
        database.AutoSize = true;
        database.Dock = DockStyle.Top;
        database.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        database.ForeColor = Color.FromArgb(15, 23, 42);
        database.Location = new Point(0, 30);
        database.Margin = new Padding(0, 0, 0, 2);
        database.MaximumSize = new Size(310, 0);
        database.Name = "database";
        database.Size = new Size(310, 23);
        database.TabIndex = 1;
        database.Text = "—";
        // 
        // lblDatabaseSize
        // 
        lblDatabaseSize.AutoSize = true;
        lblDatabaseSize.Font = new Font("Segoe UI", 8.5F);
        lblDatabaseSize.ForeColor = Color.FromArgb(100, 116, 139);
        lblDatabaseSize.Location = new Point(0, 63);
        lblDatabaseSize.Margin = new Padding(0, 8, 0, 2);
        lblDatabaseSize.Name = "lblDatabaseSize";
        lblDatabaseSize.Size = new Size(132, 20);
        lblDatabaseSize.TabIndex = 2;
        lblDatabaseSize.Text = "Kích thước hiện tại";
        lblDatabaseSize.UseMnemonic = false;
        // 
        // databaseSize
        // 
        databaseSize.AutoSize = true;
        databaseSize.Dock = DockStyle.Top;
        databaseSize.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        databaseSize.ForeColor = Color.FromArgb(15, 23, 42);
        databaseSize.Location = new Point(0, 85);
        databaseSize.Margin = new Padding(0, 0, 0, 2);
        databaseSize.MaximumSize = new Size(310, 0);
        databaseSize.Name = "databaseSize";
        databaseSize.Size = new Size(310, 23);
        databaseSize.TabIndex = 3;
        databaseSize.Text = "—";
        // 
        // lblDirectory
        // 
        lblDirectory.AutoSize = true;
        lblDirectory.Font = new Font("Segoe UI", 8.5F);
        lblDirectory.ForeColor = Color.FromArgb(100, 116, 139);
        lblDirectory.Location = new Point(0, 118);
        lblDirectory.Margin = new Padding(0, 8, 0, 2);
        lblDirectory.Name = "lblDirectory";
        lblDirectory.Size = new Size(265, 20);
        lblDirectory.TabIndex = 4;
        lblDirectory.Text = "Thư mục sao lưu (trên máy SQL Server)";
        lblDirectory.UseMnemonic = false;
        // 
        // directory
        // 
        directory.AutoSize = true;
        directory.Dock = DockStyle.Top;
        directory.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        directory.ForeColor = Color.FromArgb(15, 23, 42);
        directory.Location = new Point(0, 140);
        directory.Margin = new Padding(0, 0, 0, 2);
        directory.MaximumSize = new Size(310, 0);
        directory.Name = "directory";
        directory.Size = new Size(310, 23);
        directory.TabIndex = 5;
        directory.Text = "—";
        // 
        // lblSelectedSection
        // 
        lblSelectedSection.AutoSize = true;
        lblSelectedSection.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblSelectedSection.ForeColor = Color.FromArgb(15, 23, 42);
        lblSelectedSection.Location = new Point(0, 183);
        lblSelectedSection.Margin = new Padding(0, 18, 0, 2);
        lblSelectedSection.Name = "lblSelectedSection";
        lblSelectedSection.Size = new Size(156, 23);
        lblSelectedSection.TabIndex = 6;
        lblSelectedSection.Text = "BẢN ĐANG CHỌN";
        lblSelectedSection.UseMnemonic = false;
        // 
        // lblSelected
        // 
        lblSelected.AutoSize = true;
        lblSelected.Font = new Font("Segoe UI", 8.5F);
        lblSelected.ForeColor = Color.FromArgb(100, 116, 139);
        lblSelected.Location = new Point(0, 216);
        lblSelected.Margin = new Padding(0, 8, 0, 2);
        lblSelected.Name = "lblSelected";
        lblSelected.Size = new Size(32, 20);
        lblSelected.TabIndex = 7;
        lblSelected.Text = "File";
        lblSelected.UseMnemonic = false;
        // 
        // selected
        // 
        selected.AutoSize = true;
        selected.Dock = DockStyle.Top;
        selected.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        selected.ForeColor = Color.FromArgb(15, 23, 42);
        selected.Location = new Point(0, 238);
        selected.Margin = new Padding(0, 0, 0, 2);
        selected.MaximumSize = new Size(310, 0);
        selected.Name = "selected";
        selected.Size = new Size(310, 23);
        selected.TabIndex = 8;
        selected.Text = "—";
        // 
        // restore
        // 
        restore.BackColor = Color.White;
        restore.Cursor = Cursors.Hand;
        restore.Dock = DockStyle.Top;
        restore.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        restore.FlatStyle = FlatStyle.Flat;
        restore.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        restore.ForeColor = Color.FromArgb(220, 38, 38);
        restore.Location = new Point(0, 275);
        restore.Margin = new Padding(0, 12, 0, 0);
        restore.Name = "restore";
        restore.Size = new Size(324, 38);
        restore.TabIndex = 9;
        restore.Text = "Phục hồi từ bản đã chọn";
        restore.UseVisualStyleBackColor = false;
        // 
        // deleteFile
        // 
        deleteFile.BackColor = Color.White;
        deleteFile.Cursor = Cursors.Hand;
        deleteFile.Dock = DockStyle.Top;
        deleteFile.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        deleteFile.FlatStyle = FlatStyle.Flat;
        deleteFile.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        deleteFile.ForeColor = Color.FromArgb(220, 38, 38);
        deleteFile.Location = new Point(0, 323);
        deleteFile.Margin = new Padding(0, 10, 0, 0);
        deleteFile.Name = "deleteFile";
        deleteFile.Size = new Size(324, 38);
        deleteFile.TabIndex = 10;
        deleteFile.Text = "Xóa file sao lưu";
        deleteFile.UseVisualStyleBackColor = false;
        // 
        // backup
        // 
        backup.BackColor = Color.FromArgb(22, 163, 74);
        backup.Cursor = Cursors.Hand;
        backup.Dock = DockStyle.Bottom;
        backup.FlatAppearance.BorderSize = 0;
        backup.FlatStyle = FlatStyle.Flat;
        backup.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        backup.ForeColor = Color.White;
        backup.Location = new Point(18, 515);
        backup.Name = "backup";
        backup.Size = new Size(324, 42);
        backup.TabIndex = 2;
        backup.Text = "SAO LƯU .BAK NGAY (F2)";
        backup.UseVisualStyleBackColor = false;
        // 
        // BackupRestoreView
        // 
        Name = "BackupRestoreView";
        PageTitle = "Sao lưu & phục hồi CSDL";
        Size = new Size(1232, 621);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        backupCard.ResumeLayout(false);
        backupCard.PerformLayout();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel backupCard;
    private DataGridView grid;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colFile;
    private DataGridViewTextBoxColumn colTime;
    private DataGridViewTextBoxColumn colSize;
    private DataGridViewTextBoxColumn colBy;
    private DataGridViewTextBoxColumn colExists;
    private Button refresh;
    private Label refreshStatus;
    private Label lblBackupCard;
    private TableLayoutPanel fields;
    private Button backup;
    private Label lblDatabase;
    private Label database;
    private Label lblDatabaseSize;
    private Label databaseSize;
    private Label lblDirectory;
    private Label directory;
    private Label lblSelectedSection;
    private Label lblSelected;
    private Label selected;
    private Button restore;
    private Button deleteFile;
}
