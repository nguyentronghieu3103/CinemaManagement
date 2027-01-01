namespace Cinema.WinForms.Controls;

partial class ShowtimeListModal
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
        note = new Label();
        grid = new DataGridView();
        summary = new Label();
        close = new Button();
        colCode = new DataGridViewTextBoxColumn();
        colStartsAt = new DataGridViewTextBoxColumn();
        colMovie = new DataGridViewTextBoxColumn();
        colAuditorium = new DataGridViewTextBoxColumn();
        colStatus = new DataGridViewTextBoxColumn();
        colSold = new DataGridViewTextBoxColumn();
        colOrders = new DataGridViewTextBoxColumn();
        colRefund = new DataGridViewTextBoxColumn();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // note
        // 
        note.Location = new Point(20, 12);
        note.Name = "note";
        note.Size = new Size(860, 44);
        note.TabIndex = 0;
        note.Text = "Nội dung thông báo";
        note.TextAlign = ContentAlignment.MiddleLeft;
        note.UseMnemonic = false;
        // 
        // grid
        // 
        dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle1.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle1.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
        dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle2.BackColor = Color.White;
        dataGridViewCellStyle2.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle2.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        grid.ColumnHeadersHeight = 38;
        grid.Columns.AddRange(new DataGridViewColumn[] { colCode, colStartsAt, colMovie, colAuditorium, colStatus, colSold, colOrders, colRefund });
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(20, 60);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(860, 340);
        grid.TabIndex = 1;
        // 
        // colCode
        // 
        colCode.FillWeight = 55F;
        colCode.HeaderText = "Mã";
        colCode.Name = "colCode";
        // 
        // colStartsAt
        // 
        colStartsAt.FillWeight = 105F;
        colStartsAt.HeaderText = "Ngày giờ";
        colStartsAt.Name = "colStartsAt";
        // 
        // colMovie
        // 
        colMovie.FillWeight = 150F;
        colMovie.HeaderText = "Phim";
        colMovie.Name = "colMovie";
        // 
        // colAuditorium
        // 
        colAuditorium.FillWeight = 105F;
        colAuditorium.HeaderText = "Phòng";
        colAuditorium.Name = "colAuditorium";
        // 
        // colStatus
        // 
        colStatus.FillWeight = 80F;
        colStatus.HeaderText = "Trạng thái";
        colStatus.Name = "colStatus";
        // 
        // colSold
        // 
        colSold.FillWeight = 65F;
        colSold.HeaderText = "Vé đã bán";
        colSold.Name = "colSold";
        // 
        // colOrders
        // 
        colOrders.FillWeight = 60F;
        colOrders.HeaderText = "Hóa đơn";
        colOrders.Name = "colOrders";
        // 
        // colRefund
        // 
        colRefund.FillWeight = 80F;
        colRefund.HeaderText = "Tiền hoàn";
        colRefund.Name = "colRefund";
        // 
        // summary
        // 
        summary.ForeColor = Color.FromArgb(100, 116, 139);
        summary.Location = new Point(20, 408);
        summary.Name = "summary";
        summary.Size = new Size(860, 26);
        summary.TabIndex = 2;
        summary.Text = "0 suất · 0 vé đã bán · nếu hủy hết phải hoàn 0 hóa đơn, tổng 0 đ";
        summary.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // close
        // 
        close.BackColor = Color.White;
        close.Cursor = Cursors.Hand;
        close.DialogResult = DialogResult.Cancel;
        close.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        close.FlatStyle = FlatStyle.Flat;
        close.Font = new Font("Segoe UI", 9F);
        close.ForeColor = Color.FromArgb(15, 23, 42);
        close.Location = new Point(780, 448);
        close.Name = "close";
        close.Size = new Size(100, 36);
        close.TabIndex = 3;
        close.Text = "Đóng";
        close.UseVisualStyleBackColor = false;
        // 
        // ShowtimeListModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = close;
        ClientSize = new Size(900, 500);
        Controls.Add(note);
        Controls.Add(grid);
        Controls.Add(summary);
        Controls.Add(close);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ShowtimeListModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Suất chiếu";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label note;
    private DataGridView grid;
    private Label summary;
    private Button close;
    private DataGridViewTextBoxColumn colCode;
    private DataGridViewTextBoxColumn colStartsAt;
    private DataGridViewTextBoxColumn colMovie;
    private DataGridViewTextBoxColumn colAuditorium;
    private DataGridViewTextBoxColumn colStatus;
    private DataGridViewTextBoxColumn colSold;
    private DataGridViewTextBoxColumn colOrders;
    private DataGridViewTextBoxColumn colRefund;
}
