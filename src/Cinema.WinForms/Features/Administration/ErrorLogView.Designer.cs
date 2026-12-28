namespace Cinema.WinForms.Features.Administration;

partial class ErrorLogView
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
        colTime = new DataGridViewTextBoxColumn();
        colLevel = new DataGridViewTextBoxColumn();
        colSource = new DataGridViewTextBoxColumn();
        colMessage = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        date = new DateTimePicker();
        level = new ComboBox();
        keyword = new TextBox();
        filter = new Button();
        countLabel = new Label();
        splitter = new Splitter();
        detailCard = new Panel();
        lblDetailCard = new Label();
        details = new TextBox();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        toolbar.SuspendLayout();
        detailCard.SuspendLayout();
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
        listCard.Controls.Add(toolbar);
        listCard.Dock = DockStyle.Fill;
        listCard.Location = new Point(0, 0);
        listCard.Name = "listCard";
        listCard.Padding = new Padding(18, 16, 18, 16);
        listCard.Size = new Size(800, 543);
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colTime, colLevel, colSource, colMessage });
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
        grid.Size = new Size(764, 463);
        grid.TabIndex = 0;
        // 
        // colTime
        // 
        colTime.FillWeight = 70F;
        colTime.HeaderText = "Giờ";
        colTime.MinimumWidth = 6;
        colTime.Name = "colTime";
        colTime.ReadOnly = true;
        // 
        // colLevel
        // 
        colLevel.FillWeight = 45F;
        colLevel.HeaderText = "Mức độ";
        colLevel.MinimumWidth = 6;
        colLevel.Name = "colLevel";
        colLevel.ReadOnly = true;
        // 
        // colSource
        // 
        colSource.FillWeight = 90F;
        colSource.HeaderText = "Nguồn";
        colSource.MinimumWidth = 6;
        colSource.Name = "colSource";
        colSource.ReadOnly = true;
        // 
        // colMessage
        // 
        colMessage.FillWeight = 220F;
        colMessage.HeaderText = "Thông báo";
        colMessage.MinimumWidth = 6;
        colMessage.Name = "colMessage";
        colMessage.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(date);
        toolbar.Controls.Add(level);
        toolbar.Controls.Add(keyword);
        toolbar.Controls.Add(filter);
        toolbar.Controls.Add(countLabel);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(764, 48);
        toolbar.TabIndex = 1;
        toolbar.WrapContents = false;
        // 
        // date
        // 
        date.Checked = false;
        date.CustomFormat = "dd/MM/yyyy";
        date.Font = new Font("Segoe UI", 9.5F);
        date.Format = DateTimePickerFormat.Custom;
        date.Location = new Point(0, 4);
        date.Margin = new Padding(0, 4, 8, 0);
        date.Name = "date";
        date.ShowCheckBox = true;
        date.Size = new Size(140, 29);
        date.TabIndex = 0;
        // 
        // level
        // 
        level.DropDownStyle = ComboBoxStyle.DropDownList;
        level.Font = new Font("Segoe UI", 9.5F);
        level.Items.AddRange(new object[] { "Mọi mức độ", "Warning", "Error", "Critical" });
        level.Location = new Point(148, 4);
        level.Margin = new Padding(0, 4, 8, 0);
        level.Name = "level";
        level.Size = new Size(140, 29);
        level.TabIndex = 1;
        // 
        // keyword
        // 
        keyword.Font = new Font("Segoe UI", 9.5F);
        keyword.Location = new Point(296, 4);
        keyword.Margin = new Padding(0, 4, 8, 0);
        keyword.MaxLength = 100;
        keyword.Name = "keyword";
        keyword.PlaceholderText = "Tìm nội dung, nguồn, đường dẫn…";
        keyword.Size = new Size(220, 29);
        keyword.TabIndex = 2;
        // 
        // filter
        // 
        filter.BackColor = Color.FromArgb(37, 99, 235);
        filter.Cursor = Cursors.Hand;
        filter.FlatAppearance.BorderSize = 0;
        filter.FlatStyle = FlatStyle.Flat;
        filter.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        filter.ForeColor = Color.White;
        filter.Location = new Point(524, 0);
        filter.Margin = new Padding(0, 0, 8, 0);
        filter.Name = "filter";
        filter.Size = new Size(70, 36);
        filter.TabIndex = 3;
        filter.Text = "Lọc";
        filter.UseVisualStyleBackColor = false;
        // 
        // countLabel
        // 
        countLabel.AutoSize = true;
        countLabel.ForeColor = Color.FromArgb(100, 116, 139);
        countLabel.Location = new Point(610, 10);
        countLabel.Margin = new Padding(8, 10, 0, 0);
        countLabel.Name = "countLabel";
        countLabel.Size = new Size(0, 21);
        countLabel.TabIndex = 4;
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(800, 0);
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
        detailCard.Controls.Add(lblDetailCard);
        detailCard.Controls.Add(details);
        detailCard.Dock = DockStyle.Right;
        detailCard.Location = new Point(812, 0);
        detailCard.Name = "detailCard";
        detailCard.Padding = new Padding(18, 50, 18, 16);
        detailCard.Size = new Size(420, 543);
        detailCard.TabIndex = 2;
        // 
        // lblDetailCard
        // 
        lblDetailCard.AutoSize = true;
        lblDetailCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblDetailCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblDetailCard.Location = new Point(18, 18);
        lblDetailCard.Name = "lblDetailCard";
        lblDetailCard.Size = new Size(110, 23);
        lblDetailCard.TabIndex = 0;
        lblDetailCard.Text = "CHI TIẾT LỖI";
        lblDetailCard.UseMnemonic = false;
        // 
        // details
        // 
        details.BackColor = Color.FromArgb(241, 245, 249);
        details.BorderStyle = BorderStyle.None;
        details.Dock = DockStyle.Fill;
        details.Font = new Font("Consolas", 9F);
        details.Location = new Point(18, 50);
        details.Multiline = true;
        details.Name = "details";
        details.ReadOnly = true;
        details.ScrollBars = ScrollBars.Vertical;
        details.Size = new Size(384, 477);
        details.TabIndex = 1;
        details.Text = "Chọn một dòng để xem chi tiết và stack trace.";
        // 
        // ErrorLogView
        // 
        Name = "ErrorLogView";
        PageTitle = "Nhật ký lỗi";
        Size = new Size(1232, 591);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        detailCard.ResumeLayout(false);
        detailCard.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel detailCard;
    private DataGridView grid;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colTime;
    private DataGridViewTextBoxColumn colLevel;
    private DataGridViewTextBoxColumn colSource;
    private DataGridViewTextBoxColumn colMessage;
    private DateTimePicker date;
    private ComboBox level;
    private TextBox keyword;
    private Button filter;
    private Label countLabel;
    private Label lblDetailCard;
    private TextBox details;
}
