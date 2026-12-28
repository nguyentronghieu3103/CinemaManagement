namespace Cinema.WinForms.Features.MovieManagement;

partial class UpcomingShowtimesModal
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
        pickAll = new CheckBox();
        grid = new DataGridView();
        summary = new Label();
        lblReason = new Label();
        reason = new TextBox();
        cancelShows = new Button();
        close = new Button();
        colPick = new DataGridViewCheckBoxColumn();
        colCode = new DataGridViewTextBoxColumn();
        colStartsAt = new DataGridViewTextBoxColumn();
        colAuditorium = new DataGridViewTextBoxColumn();
        colStatus = new DataGridViewTextBoxColumn();
        colSold = new DataGridViewTextBoxColumn();
        colOrders = new DataGridViewTextBoxColumn();
        colRefund = new DataGridViewTextBoxColumn();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // pickAll
        // 
        pickAll.AutoSize = true;
        pickAll.Location = new Point(20, 16);
        pickAll.Name = "pickAll";
        pickAll.Size = new Size(110, 25);
        pickAll.TabIndex = 0;
        pickAll.Text = "Chọn tất cả";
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colPick, colCode, colStartsAt, colAuditorium, colStatus, colSold, colOrders, colRefund });
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(20, 46);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.RowHeadersVisible = false;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(780, 370);
        grid.TabIndex = 1;
        // 
        // colPick
        // 
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleCenter;
        dataGridViewCellStyle3.NullValue = false;
        colPick.DefaultCellStyle = dataGridViewCellStyle3;
        colPick.FillWeight = 45F;
        colPick.HeaderText = "Chọn";
        colPick.Name = "colPick";
        // 
        // colCode
        // 
        colCode.FillWeight = 60F;
        colCode.HeaderText = "Mã";
        colCode.Name = "colCode";
        colCode.ReadOnly = true;
        // 
        // colStartsAt
        // 
        colStartsAt.FillWeight = 105F;
        colStartsAt.HeaderText = "Ngày giờ";
        colStartsAt.Name = "colStartsAt";
        colStartsAt.ReadOnly = true;
        // 
        // colAuditorium
        // 
        colAuditorium.FillWeight = 135F;
        colAuditorium.HeaderText = "Phòng";
        colAuditorium.Name = "colAuditorium";
        colAuditorium.ReadOnly = true;
        // 
        // colStatus
        // 
        colStatus.FillWeight = 70F;
        colStatus.HeaderText = "Trạng thái";
        colStatus.Name = "colStatus";
        colStatus.ReadOnly = true;
        // 
        // colSold
        // 
        colSold.FillWeight = 65F;
        colSold.HeaderText = "Vé đã bán";
        colSold.Name = "colSold";
        colSold.ReadOnly = true;
        // 
        // colOrders
        // 
        colOrders.FillWeight = 60F;
        colOrders.HeaderText = "Hóa đơn";
        colOrders.Name = "colOrders";
        colOrders.ReadOnly = true;
        // 
        // colRefund
        // 
        colRefund.FillWeight = 75F;
        colRefund.HeaderText = "Tiền hoàn";
        colRefund.Name = "colRefund";
        colRefund.ReadOnly = true;
        // 
        // summary
        // 
        summary.AutoEllipsis = true;
        summary.Location = new Point(20, 424);
        summary.Name = "summary";
        summary.Size = new Size(780, 24);
        summary.TabIndex = 2;
        summary.Text = "Phim không còn suất sắp chiếu.";
        summary.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(20, 460);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(80, 21);
        lblReason.TabIndex = 3;
        lblReason.Text = "Lý do hủy:";
        // 
        // reason
        // 
        reason.Location = new Point(110, 456);
        reason.MaxLength = 400;
        reason.Name = "reason";
        reason.PlaceholderText = "Ví dụ: phim ít khách, ngừng chiếu sớm";
        reason.Size = new Size(690, 29);
        reason.TabIndex = 4;
        // 
        // cancelShows
        // 
        cancelShows.BackColor = Color.White;
        cancelShows.Cursor = Cursors.Hand;
        cancelShows.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        cancelShows.FlatStyle = FlatStyle.Flat;
        cancelShows.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        cancelShows.ForeColor = Color.FromArgb(220, 38, 38);
        cancelShows.Location = new Point(530, 506);
        cancelShows.Name = "cancelShows";
        cancelShows.Size = new Size(160, 36);
        cancelShows.TabIndex = 5;
        cancelShows.Text = "Hủy suất đã chọn";
        cancelShows.UseVisualStyleBackColor = false;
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
        close.Location = new Point(700, 506);
        close.Name = "close";
        close.Size = new Size(100, 36);
        close.TabIndex = 6;
        close.Text = "Đóng";
        close.UseVisualStyleBackColor = false;
        // 
        // UpcomingShowtimesModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = close;
        ClientSize = new Size(820, 560);
        Controls.Add(pickAll);
        Controls.Add(grid);
        Controls.Add(summary);
        Controls.Add(lblReason);
        Controls.Add(reason);
        Controls.Add(cancelShows);
        Controls.Add(close);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "UpcomingShowtimesModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Suất còn lại - Tên phim";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private CheckBox pickAll;
    private DataGridView grid;
    private Label summary;
    private Label lblReason;
    private TextBox reason;
    private Button cancelShows;
    private Button close;
    private DataGridViewCheckBoxColumn colPick;
    private DataGridViewTextBoxColumn colCode;
    private DataGridViewTextBoxColumn colStartsAt;
    private DataGridViewTextBoxColumn colAuditorium;
    private DataGridViewTextBoxColumn colStatus;
    private DataGridViewTextBoxColumn colSold;
    private DataGridViewTextBoxColumn colOrders;
    private DataGridViewTextBoxColumn colRefund;
}
