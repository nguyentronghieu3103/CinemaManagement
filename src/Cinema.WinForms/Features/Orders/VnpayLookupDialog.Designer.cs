namespace Cinema.WinForms.Features.Orders;

partial class VnpayLookupDialog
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
        layout = new TableLayoutPanel();
        search = new TextBox();
        find = new Button();
        status = new Label();
        grid = new DataGridView();
        colTime = new DataGridViewTextBoxColumn();
        colOrder = new DataGridViewTextBoxColumn();
        colCustomer = new DataGridViewTextBoxColumn();
        colShowtime = new DataGridViewTextBoxColumn();
        colAmount = new DataGridViewTextBoxColumn();
        colBank = new DataGridViewTextBoxColumn();
        colState = new DataGridViewTextBoxColumn();
        colDetail = new DataGridViewTextBoxColumn();
        layout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        layout.Controls.Add(search, 0, 0);
        layout.Controls.Add(find, 1, 0);
        layout.Controls.Add(status, 0, 1);
        layout.Controls.Add(grid, 0, 2);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.Padding = new Padding(12);
        layout.RowCount = 3;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Size = new Size(1000, 480);
        layout.TabIndex = 0;
        // 
        // search
        // 
        search.Dock = DockStyle.Fill;
        search.Font = new Font("Segoe UI", 9.5F);
        search.Location = new Point(12, 18);
        search.Margin = new Padding(0, 6, 8, 0);
        search.MaxLength = 100;
        search.Name = "search";
        search.PlaceholderText = "Số điện thoại, mã đơn hoặc mã giao dịch VNPAY";
        search.Size = new Size(848, 29);
        search.TabIndex = 0;
        // 
        // find
        // 
        find.BackColor = Color.FromArgb(37, 99, 235);
        find.Cursor = Cursors.Hand;
        find.Dock = DockStyle.Fill;
        find.FlatAppearance.BorderSize = 0;
        find.FlatStyle = FlatStyle.Flat;
        find.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        find.ForeColor = Color.White;
        find.Location = new Point(871, 15);
        find.Name = "find";
        find.Size = new Size(114, 36);
        find.TabIndex = 1;
        find.Text = "Tra cứu";
        find.UseVisualStyleBackColor = false;
        // 
        // status
        // 
        layout.SetColumnSpan(status, 2);
        status.Dock = DockStyle.Fill;
        status.ForeColor = Color.FromArgb(100, 116, 139);
        status.Location = new Point(15, 54);
        status.Name = "status";
        status.Size = new Size(970, 32);
        status.TabIndex = 2;
        status.Text = "Khách lẻ tại quầy không lưu số điện thoại, hãy tra bằng mã đơn hoặc mã giao dịch VNPAY.";
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.UseMnemonic = false;
        // 
        // grid
        // 
        grid.AllowUserToAddRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colTime, colOrder, colCustomer, colShowtime, colAmount, colBank, colState, colDetail });
        layout.SetColumnSpan(grid, 2);
        dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle2.BackColor = Color.White;
        dataGridViewCellStyle2.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle2.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        grid.Dock = DockStyle.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(15, 89);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 51;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(970, 376);
        grid.TabIndex = 3;
        // 
        // colTime
        // 
        colTime.FillWeight = 70F;
        colTime.HeaderText = "Thời gian";
        colTime.MinimumWidth = 6;
        colTime.Name = "colTime";
        colTime.ReadOnly = true;
        // 
        // colOrder
        // 
        colOrder.FillWeight = 105F;
        colOrder.HeaderText = "Đơn hàng";
        colOrder.MinimumWidth = 6;
        colOrder.Name = "colOrder";
        colOrder.ReadOnly = true;
        // 
        // colCustomer
        // 
        colCustomer.FillWeight = 95F;
        colCustomer.HeaderText = "Khách";
        colCustomer.MinimumWidth = 6;
        colCustomer.Name = "colCustomer";
        colCustomer.ReadOnly = true;
        // 
        // colShowtime
        // 
        colShowtime.FillWeight = 95F;
        colShowtime.HeaderText = "Suất chiếu";
        colShowtime.MinimumWidth = 6;
        colShowtime.Name = "colShowtime";
        colShowtime.ReadOnly = true;
        // 
        // colAmount
        // 
        colAmount.FillWeight = 60F;
        colAmount.HeaderText = "Số tiền";
        colAmount.MinimumWidth = 6;
        colAmount.Name = "colAmount";
        colAmount.ReadOnly = true;
        // 
        // colBank
        // 
        colBank.FillWeight = 65F;
        colBank.HeaderText = "Mã VNPAY";
        colBank.MinimumWidth = 6;
        colBank.Name = "colBank";
        colBank.ReadOnly = true;
        // 
        // colState
        // 
        colState.FillWeight = 90F;
        colState.HeaderText = "Trạng thái";
        colState.MinimumWidth = 6;
        colState.Name = "colState";
        colState.ReadOnly = true;
        // 
        // colDetail
        // 
        colDetail.FillWeight = 200F;
        colDetail.HeaderText = "Trả lời khách";
        colDetail.MinimumWidth = 6;
        colDetail.Name = "colDetail";
        colDetail.ReadOnly = true;
        // 
        // VnpayLookupDialog
        // 
        AcceptButton = find;
        BackColor = Color.FromArgb(241, 245, 249);
        ClientSize = new Size(1000, 480);
        Controls.Add(layout);
        MinimizeBox = false;
        MinimumSize = new Size(800, 360);
        Name = "VnpayLookupDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Tra giao dịch VNPAY";
        layout.ResumeLayout(false);
        layout.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel layout;
    private TextBox search;
    private Button find;
    private Label status;
    private DataGridView grid;
    private DataGridViewTextBoxColumn colTime;
    private DataGridViewTextBoxColumn colOrder;
    private DataGridViewTextBoxColumn colCustomer;
    private DataGridViewTextBoxColumn colShowtime;
    private DataGridViewTextBoxColumn colAmount;
    private DataGridViewTextBoxColumn colBank;
    private DataGridViewTextBoxColumn colState;
    private DataGridViewTextBoxColumn colDetail;
}
