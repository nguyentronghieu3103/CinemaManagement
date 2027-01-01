namespace Cinema.WinForms.Features.AuditoriumManagement;

partial class SeatLockImpactModal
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
        lblReason = new Label();
        reason = new TextBox();
        warning = new Label();
        confirm = new Button();
        back = new Button();
        colStartsAt = new DataGridViewTextBoxColumn();
        colMovie = new DataGridViewTextBoxColumn();
        colSeats = new DataGridViewTextBoxColumn();
        colTickets = new DataGridViewTextBoxColumn();
        colCustomer = new DataGridViewTextBoxColumn();
        colRefund = new DataGridViewTextBoxColumn();
        colAction = new DataGridViewTextBoxColumn();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // note
        // 
        note.Location = new Point(20, 14);
        note.Name = "note";
        note.Size = new Size(880, 44);
        note.TabIndex = 0;
        note.Text = "Khóa ghế sẽ tạo khoản hoàn 100% cho 1 hóa đơn, tổng 90.000 đ. Mỗi hóa đơn được hoàn toàn bộ, kể cả các ghế khác và bắp nước mua chung.";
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colStartsAt, colMovie, colSeats, colTickets, colCustomer, colRefund, colAction });
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(20, 62);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(880, 290);
        grid.TabIndex = 1;
        // 
        // colStartsAt
        // 
        colStartsAt.FillWeight = 85F;
        colStartsAt.HeaderText = "Suất";
        colStartsAt.Name = "colStartsAt";
        // 
        // colMovie
        // 
        colMovie.FillWeight = 120F;
        colMovie.HeaderText = "Phim";
        colMovie.Name = "colMovie";
        // 
        // colSeats
        // 
        colSeats.FillWeight = 50F;
        colSeats.HeaderText = "Ghế";
        colSeats.Name = "colSeats";
        // 
        // colTickets
        // 
        colTickets.FillWeight = 120F;
        colTickets.HeaderText = "Mã vé";
        colTickets.Name = "colTickets";
        // 
        // colCustomer
        // 
        colCustomer.FillWeight = 120F;
        colCustomer.HeaderText = "Khách";
        colCustomer.Name = "colCustomer";
        // 
        // colRefund
        // 
        colRefund.FillWeight = 70F;
        colRefund.HeaderText = "Tiền hoàn";
        colRefund.Name = "colRefund";
        // 
        // colAction
        // 
        colAction.FillWeight = 110F;
        colAction.HeaderText = "Xử lý";
        colAction.Name = "colAction";
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(20, 370);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(88, 21);
        lblReason.TabIndex = 2;
        lblReason.Text = "Lý do khóa:";
        // 
        // reason
        // 
        reason.Location = new Point(120, 366);
        reason.MaxLength = 200;
        reason.Name = "reason";
        reason.PlaceholderText = "Ví dụ: ghế gãy tay vịn, chờ sửa";
        reason.Size = new Size(780, 29);
        reason.TabIndex = 3;
        // 
        // warning
        // 
        warning.BackColor = Color.FromArgb(254, 243, 199);
        warning.ForeColor = Color.FromArgb(146, 64, 14);
        warning.Location = new Point(20, 402);
        warning.Name = "warning";
        warning.Padding = new Padding(10, 4, 10, 4);
        warning.Size = new Size(880, 44);
        warning.TabIndex = 4;
        warning.Text = "⚠ Không còn Quản lý hoặc Admin nào khác đang hoạt động để duyệt khoản hoàn. Hãy tạo hoặc mở khóa một tài khoản Quản lý (có quyền Duyệt hoàn tiền) để duyệt.";
        warning.TextAlign = ContentAlignment.MiddleLeft;
        warning.Visible = false;
        // 
        // confirm
        // 
        confirm.BackColor = Color.White;
        confirm.Cursor = Cursors.Hand;
        confirm.DialogResult = DialogResult.OK;
        confirm.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        confirm.FlatStyle = FlatStyle.Flat;
        confirm.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        confirm.ForeColor = Color.FromArgb(220, 38, 38);
        confirm.Location = new Point(550, 468);
        confirm.Name = "confirm";
        confirm.Size = new Size(200, 36);
        confirm.TabIndex = 5;
        confirm.Text = "Khóa ghế và hoàn tiền";
        confirm.UseVisualStyleBackColor = false;
        // 
        // back
        // 
        back.BackColor = Color.White;
        back.Cursor = Cursors.Hand;
        back.DialogResult = DialogResult.Cancel;
        back.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        back.FlatStyle = FlatStyle.Flat;
        back.Font = new Font("Segoe UI", 9F);
        back.ForeColor = Color.FromArgb(15, 23, 42);
        back.Location = new Point(760, 468);
        back.Name = "back";
        back.Size = new Size(140, 36);
        back.TabIndex = 6;
        back.Text = "Hủy thao tác";
        back.UseVisualStyleBackColor = false;
        // 
        // SeatLockImpactModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = back;
        ClientSize = new Size(920, 522);
        Controls.Add(note);
        Controls.Add(grid);
        Controls.Add(lblReason);
        Controls.Add(reason);
        Controls.Add(warning);
        Controls.Add(confirm);
        Controls.Add(back);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "SeatLockImpactModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Ghế đã có người mua";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label note;
    private DataGridView grid;
    private Label lblReason;
    private TextBox reason;
    private Label warning;
    private Button confirm;
    private Button back;
    private DataGridViewTextBoxColumn colStartsAt;
    private DataGridViewTextBoxColumn colMovie;
    private DataGridViewTextBoxColumn colSeats;
    private DataGridViewTextBoxColumn colTickets;
    private DataGridViewTextBoxColumn colCustomer;
    private DataGridViewTextBoxColumn colRefund;
    private DataGridViewTextBoxColumn colAction;
}
