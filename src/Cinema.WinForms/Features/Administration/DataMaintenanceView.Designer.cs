namespace Cinema.WinForms.Features.Administration;

partial class DataMaintenanceView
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
        colItem = new DataGridViewTextBoxColumn();
        colCount = new DataGridViewTextBoxColumn();
        colResult = new DataGridViewTextBoxColumn();
        colDescription = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        check = new Button();
        checkedAt = new Label();
        lblHint = new Label();
        splitter = new Splitter();
        cleanupCard = new Panel();
        lblCleanupCard = new Label();
        fields = new TableLayoutPanel();
        lblDatabaseSize = new Label();
        databaseSize = new Label();
        lblFixable = new Label();
        fixable = new Label();
        cleanup = new Button();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        toolbar.SuspendLayout();
        cleanupCard.SuspendLayout();
        fields.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(listCard);
        Body.Controls.Add(splitter);
        Body.Controls.Add(cleanupCard);
        Body.Size = new Size(1232, 543);
        // 
        // listCard
        // 
        listCard.BackColor = Color.White;
        listCard.Controls.Add(grid);
        listCard.Controls.Add(toolbar);
        listCard.Controls.Add(lblHint);
        listCard.Dock = DockStyle.Fill;
        listCard.Location = new Point(0, 0);
        listCard.Name = "listCard";
        listCard.Padding = new Padding(18, 16, 18, 16);
        listCard.Size = new Size(880, 543);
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colItem, colCount, colResult, colDescription });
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
        grid.Size = new Size(844, 437);
        grid.TabIndex = 0;
        // 
        // colItem
        // 
        colItem.FillWeight = 170F;
        colItem.HeaderText = "Hạng mục kiểm tra";
        colItem.MinimumWidth = 6;
        colItem.Name = "colItem";
        colItem.ReadOnly = true;
        // 
        // colCount
        // 
        colCount.FillWeight = 40F;
        colCount.HeaderText = "Số lượng";
        colCount.MinimumWidth = 6;
        colCount.Name = "colCount";
        colCount.ReadOnly = true;
        // 
        // colResult
        // 
        colResult.FillWeight = 50F;
        colResult.HeaderText = "Kết quả";
        colResult.MinimumWidth = 6;
        colResult.Name = "colResult";
        colResult.ReadOnly = true;
        // 
        // colDescription
        // 
        colDescription.FillWeight = 220F;
        colDescription.HeaderText = "Mô tả";
        colDescription.MinimumWidth = 6;
        colDescription.Name = "colDescription";
        colDescription.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(check);
        toolbar.Controls.Add(checkedAt);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(844, 48);
        toolbar.TabIndex = 1;
        toolbar.WrapContents = false;
        // 
        // check
        // 
        check.BackColor = Color.FromArgb(37, 99, 235);
        check.Cursor = Cursors.Hand;
        check.FlatAppearance.BorderSize = 0;
        check.FlatStyle = FlatStyle.Flat;
        check.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        check.ForeColor = Color.White;
        check.Location = new Point(0, 0);
        check.Margin = new Padding(0, 0, 8, 0);
        check.Name = "check";
        check.Size = new Size(190, 36);
        check.TabIndex = 0;
        check.Text = "Chạy kiểm tra toàn vẹn";
        check.UseVisualStyleBackColor = false;
        // 
        // checkedAt
        // 
        checkedAt.AutoSize = true;
        checkedAt.ForeColor = Color.FromArgb(100, 116, 139);
        checkedAt.Location = new Point(206, 10);
        checkedAt.Margin = new Padding(8, 10, 0, 0);
        checkedAt.Name = "checkedAt";
        checkedAt.Size = new Size(0, 21);
        checkedAt.TabIndex = 1;
        // 
        // lblHint
        // 
        lblHint.Dock = DockStyle.Bottom;
        lblHint.Font = new Font("Segoe UI", 8.5F);
        lblHint.ForeColor = Color.FromArgb(100, 116, 139);
        lblHint.Location = new Point(18, 501);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(844, 26);
        lblHint.TabIndex = 2;
        lblHint.Text = "Nhấp đúp vào dòng có cảnh báo để xem đơn, vé và suất.";
        lblHint.TextAlign = ContentAlignment.BottomLeft;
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
        splitter.Size = new Size(12, 543);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // cleanupCard
        // 
        cleanupCard.BackColor = Color.White;
        cleanupCard.Controls.Add(lblCleanupCard);
        cleanupCard.Controls.Add(fields);
        cleanupCard.Controls.Add(cleanup);
        cleanupCard.Dock = DockStyle.Right;
        cleanupCard.Location = new Point(892, 0);
        cleanupCard.Name = "cleanupCard";
        cleanupCard.Padding = new Padding(18, 50, 18, 16);
        cleanupCard.Size = new Size(340, 543);
        cleanupCard.TabIndex = 2;
        // 
        // lblCleanupCard
        // 
        lblCleanupCard.AutoSize = true;
        lblCleanupCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblCleanupCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblCleanupCard.Location = new Point(18, 18);
        lblCleanupCard.Name = "lblCleanupCard";
        lblCleanupCard.Size = new Size(196, 23);
        lblCleanupCard.TabIndex = 0;
        lblCleanupCard.Text = "DỌN DẸP DỮ LIỆU RÁC";
        lblCleanupCard.UseMnemonic = false;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblDatabaseSize, 0, 0);
        fields.Controls.Add(databaseSize, 0, 1);
        fields.Controls.Add(lblFixable, 0, 2);
        fields.Controls.Add(fixable, 0, 3);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(18, 50);
        fields.Name = "fields";
        fields.RowCount = 4;
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.Size = new Size(304, 110);
        fields.TabIndex = 1;
        // 
        // lblDatabaseSize
        // 
        lblDatabaseSize.AutoSize = true;
        lblDatabaseSize.Font = new Font("Segoe UI", 8.5F);
        lblDatabaseSize.ForeColor = Color.FromArgb(100, 116, 139);
        lblDatabaseSize.Location = new Point(0, 8);
        lblDatabaseSize.Margin = new Padding(0, 8, 0, 2);
        lblDatabaseSize.Name = "lblDatabaseSize";
        lblDatabaseSize.Size = new Size(118, 20);
        lblDatabaseSize.TabIndex = 0;
        lblDatabaseSize.Text = "Kích thước CSDL";
        lblDatabaseSize.UseMnemonic = false;
        // 
        // databaseSize
        // 
        databaseSize.AutoSize = true;
        databaseSize.Dock = DockStyle.Top;
        databaseSize.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        databaseSize.ForeColor = Color.FromArgb(15, 23, 42);
        databaseSize.Location = new Point(0, 30);
        databaseSize.Margin = new Padding(0, 0, 0, 2);
        databaseSize.Name = "databaseSize";
        databaseSize.Size = new Size(304, 23);
        databaseSize.TabIndex = 1;
        databaseSize.Text = "—";
        // 
        // lblFixable
        // 
        lblFixable.AutoSize = true;
        lblFixable.Font = new Font("Segoe UI", 8.5F);
        lblFixable.ForeColor = Color.FromArgb(100, 116, 139);
        lblFixable.Location = new Point(0, 63);
        lblFixable.Margin = new Padding(0, 8, 0, 2);
        lblFixable.Name = "lblFixable";
        lblFixable.Size = new Size(105, 20);
        lblFixable.TabIndex = 2;
        lblFixable.Text = "Mục dọn được";
        lblFixable.UseMnemonic = false;
        // 
        // fixable
        // 
        fixable.AutoSize = true;
        fixable.Dock = DockStyle.Top;
        fixable.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        fixable.ForeColor = Color.FromArgb(15, 23, 42);
        fixable.Location = new Point(0, 85);
        fixable.Margin = new Padding(0, 0, 0, 2);
        fixable.Name = "fixable";
        fixable.Size = new Size(304, 23);
        fixable.TabIndex = 3;
        fixable.Text = "—";
        // 
        // cleanup
        // 
        cleanup.BackColor = Color.FromArgb(220, 38, 38);
        cleanup.Cursor = Cursors.Hand;
        cleanup.Dock = DockStyle.Bottom;
        cleanup.FlatAppearance.BorderSize = 0;
        cleanup.FlatStyle = FlatStyle.Flat;
        cleanup.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        cleanup.ForeColor = Color.White;
        cleanup.Location = new Point(18, 485);
        cleanup.Name = "cleanup";
        cleanup.Size = new Size(304, 42);
        cleanup.TabIndex = 2;
        cleanup.Text = "DỌN DẸP NGAY (F2)";
        cleanup.UseVisualStyleBackColor = false;
        // 
        // DataMaintenanceView
        // 
        Name = "DataMaintenanceView";
        PageTitle = "Bảo trì dữ liệu";
        Size = new Size(1232, 591);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        cleanupCard.ResumeLayout(false);
        cleanupCard.PerformLayout();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel cleanupCard;
    private DataGridView grid;
    private FlowLayoutPanel toolbar;
    private Label lblHint;
    private DataGridViewTextBoxColumn colItem;
    private DataGridViewTextBoxColumn colCount;
    private DataGridViewTextBoxColumn colResult;
    private DataGridViewTextBoxColumn colDescription;
    private Button check;
    private Label checkedAt;
    private Label lblCleanupCard;
    private TableLayoutPanel fields;
    private Button cleanup;
    private Label lblDatabaseSize;
    private Label databaseSize;
    private Label lblFixable;
    private Label fixable;
}
