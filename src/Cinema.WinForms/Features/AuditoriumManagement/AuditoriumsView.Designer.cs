namespace Cinema.WinForms.Features.AuditoriumManagement;

partial class AuditoriumsView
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
        colCode = new DataGridViewTextBoxColumn();
        colName = new DataGridViewTextBoxColumn();
        colScreen = new DataGridViewTextBoxColumn();
        colRows = new DataGridViewTextBoxColumn();
        colCols = new DataGridViewTextBoxColumn();
        colSeats = new DataGridViewTextBoxColumn();
        colMix = new DataGridViewTextBoxColumn();
        colStatus = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        add = new Button();
        edit = new Button();
        seatMap = new Button();
        remove = new Button();
        refresh = new Button();
        refreshStatus = new Label();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        toolbar.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(listCard);
        Body.Size = new Size(1232, 393);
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
        listCard.Size = new Size(1232, 393);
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colCode, colName, colScreen, colRows, colCols, colSeats, colMix, colStatus });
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
        grid.Size = new Size(1196, 313);
        grid.TabIndex = 0;
        // 
        // colCode
        // 
        colCode.FillWeight = 50F;
        colCode.HeaderText = "Mã";
        colCode.MinimumWidth = 6;
        colCode.Name = "colCode";
        colCode.ReadOnly = true;
        // 
        // colName
        // 
        colName.FillWeight = 90F;
        colName.HeaderText = "Phòng";
        colName.MinimumWidth = 6;
        colName.Name = "colName";
        colName.ReadOnly = true;
        // 
        // colScreen
        // 
        colScreen.FillWeight = 55F;
        colScreen.HeaderText = "Màn hình";
        colScreen.MinimumWidth = 6;
        colScreen.Name = "colScreen";
        colScreen.ReadOnly = true;
        // 
        // colRows
        // 
        colRows.FillWeight = 45F;
        colRows.HeaderText = "Hàng";
        colRows.MinimumWidth = 6;
        colRows.Name = "colRows";
        colRows.ReadOnly = true;
        // 
        // colCols
        // 
        colCols.FillWeight = 45F;
        colCols.HeaderText = "Cột";
        colCols.MinimumWidth = 6;
        colCols.Name = "colCols";
        colCols.ReadOnly = true;
        // 
        // colSeats
        // 
        colSeats.FillWeight = 55F;
        colSeats.HeaderText = "Số ghế";
        colSeats.MinimumWidth = 6;
        colSeats.Name = "colSeats";
        colSeats.ReadOnly = true;
        // 
        // colMix
        // 
        colMix.FillWeight = 120F;
        colMix.HeaderText = "Thường / VIP / Đôi / Khóa";
        colMix.MinimumWidth = 6;
        colMix.Name = "colMix";
        colMix.ReadOnly = true;
        // 
        // colStatus
        // 
        colStatus.FillWeight = 70F;
        colStatus.HeaderText = "Trạng thái";
        colStatus.MinimumWidth = 6;
        colStatus.Name = "colStatus";
        colStatus.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(add);
        toolbar.Controls.Add(edit);
        toolbar.Controls.Add(seatMap);
        toolbar.Controls.Add(remove);
        toolbar.Controls.Add(refresh);
        toolbar.Controls.Add(refreshStatus);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(1196, 48);
        toolbar.TabIndex = 1;
        toolbar.WrapContents = false;
        // 
        // add
        // 
        add.BackColor = Color.FromArgb(37, 99, 235);
        add.Cursor = Cursors.Hand;
        add.FlatAppearance.BorderSize = 0;
        add.FlatStyle = FlatStyle.Flat;
        add.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        add.ForeColor = Color.White;
        add.Location = new Point(0, 0);
        add.Margin = new Padding(0, 0, 8, 0);
        add.Name = "add";
        add.Size = new Size(140, 36);
        add.TabIndex = 0;
        add.Text = "+ Thêm phòng";
        add.UseVisualStyleBackColor = false;
        // 
        // edit
        // 
        edit.BackColor = Color.White;
        edit.Cursor = Cursors.Hand;
        edit.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        edit.FlatStyle = FlatStyle.Flat;
        edit.Font = new Font("Segoe UI", 9F);
        edit.ForeColor = Color.FromArgb(15, 23, 42);
        edit.Location = new Point(148, 0);
        edit.Margin = new Padding(0, 0, 8, 0);
        edit.Name = "edit";
        edit.Size = new Size(125, 36);
        edit.TabIndex = 1;
        edit.Text = "Sửa thông tin";
        edit.UseVisualStyleBackColor = false;
        // 
        // seatMap
        // 
        seatMap.BackColor = Color.White;
        seatMap.Cursor = Cursors.Hand;
        seatMap.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        seatMap.FlatStyle = FlatStyle.Flat;
        seatMap.Font = new Font("Segoe UI", 9F);
        seatMap.ForeColor = Color.FromArgb(15, 23, 42);
        seatMap.Location = new Point(281, 0);
        seatMap.Margin = new Padding(0, 0, 8, 0);
        seatMap.Name = "seatMap";
        seatMap.Size = new Size(110, 36);
        seatMap.TabIndex = 2;
        seatMap.Text = "Sơ đồ ghế";
        seatMap.UseVisualStyleBackColor = false;
        // 
        // remove
        // 
        remove.BackColor = Color.White;
        remove.Cursor = Cursors.Hand;
        remove.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        remove.FlatStyle = FlatStyle.Flat;
        remove.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        remove.ForeColor = Color.FromArgb(220, 38, 38);
        remove.Location = new Point(399, 0);
        remove.Margin = new Padding(0, 0, 8, 0);
        remove.Name = "remove";
        remove.Size = new Size(110, 36);
        remove.TabIndex = 3;
        remove.Text = "Xóa phòng";
        remove.UseVisualStyleBackColor = false;
        // 
        // refresh
        // 
        refresh.BackColor = Color.White;
        refresh.Cursor = Cursors.Hand;
        refresh.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        refresh.FlatStyle = FlatStyle.Flat;
        refresh.Font = new Font("Segoe UI", 9F);
        refresh.ForeColor = Color.FromArgb(15, 23, 42);
        refresh.Location = new Point(517, 0);
        refresh.Margin = new Padding(0, 0, 8, 0);
        refresh.Name = "refresh";
        refresh.Size = new Size(95, 36);
        refresh.TabIndex = 4;
        refresh.Text = "Làm mới";
        refresh.UseVisualStyleBackColor = false;
        // 
        // refreshStatus
        // 
        refreshStatus.AutoSize = true;
        refreshStatus.Font = new Font("Segoe UI", 8.5F);
        refreshStatus.ForeColor = Color.FromArgb(100, 116, 139);
        refreshStatus.Location = new Point(628, 10);
        refreshStatus.Margin = new Padding(8, 10, 0, 0);
        refreshStatus.Name = "refreshStatus";
        refreshStatus.Size = new Size(0, 20);
        refreshStatus.TabIndex = 5;
        // 
        // AuditoriumsView
        // 
        Name = "AuditoriumsView";
        PageTitle = "Quản lý phòng chiếu";
        Size = new Size(1232, 441);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private DataGridView grid;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colCode;
    private DataGridViewTextBoxColumn colName;
    private DataGridViewTextBoxColumn colScreen;
    private DataGridViewTextBoxColumn colRows;
    private DataGridViewTextBoxColumn colCols;
    private DataGridViewTextBoxColumn colSeats;
    private DataGridViewTextBoxColumn colMix;
    private DataGridViewTextBoxColumn colStatus;
    private Button add;
    private Button edit;
    private Button seatMap;
    private Button remove;
    private Button refresh;
    private Label refreshStatus;
}
