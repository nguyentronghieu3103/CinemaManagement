namespace Cinema.WinForms.Features.Administration;

partial class IntegrityDetailModal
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
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle4 = new DataGridViewCellStyle();
        note = new Label();
        grid = new DataGridView();
        colOrder = new DataGridViewTextBoxColumn();
        colTicket = new DataGridViewTextBoxColumn();
        colShowtime = new DataGridViewTextBoxColumn();
        colCustomer = new DataGridViewTextBoxColumn();
        colNote = new DataGridViewTextBoxColumn();
        refund = new Button();
        close = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // note
        // 
        note.Location = new Point(20, 12);
        note.Name = "note";
        note.Size = new Size(960, 30);
        note.TabIndex = 0;
        note.Text = "Vé ở suất đã hủy: 3 (hiện 0 dòng đầu)";
        note.TextAlign = ContentAlignment.MiddleLeft;
        note.UseMnemonic = false;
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
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle3.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle3.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle3.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle3.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle3.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle3.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
        grid.ColumnHeadersHeight = 38;
        grid.Columns.AddRange(new DataGridViewColumn[] { colOrder, colTicket, colShowtime, colCustomer, colNote });
        dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle4.BackColor = Color.White;
        dataGridViewCellStyle4.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle4.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle4.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle4.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle4.WrapMode = DataGridViewTriState.False;
        grid.DefaultCellStyle = dataGridViewCellStyle4;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(20, 46);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 51;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(960, 390);
        grid.TabIndex = 1;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // colOrder
        // 
        colOrder.FillWeight = 95F;
        colOrder.HeaderText = "Mã đơn";
        colOrder.MinimumWidth = 6;
        colOrder.Name = "colOrder";
        colOrder.ReadOnly = true;
        // 
        // colTicket
        // 
        colTicket.FillWeight = 95F;
        colTicket.HeaderText = "Mã vé";
        colTicket.MinimumWidth = 6;
        colTicket.Name = "colTicket";
        colTicket.ReadOnly = true;
        // 
        // colShowtime
        // 
        colShowtime.FillWeight = 190F;
        colShowtime.HeaderText = "Suất chiếu";
        colShowtime.MinimumWidth = 6;
        colShowtime.Name = "colShowtime";
        colShowtime.ReadOnly = true;
        // 
        // colCustomer
        // 
        colCustomer.HeaderText = "Khách";
        colCustomer.MinimumWidth = 6;
        colCustomer.Name = "colCustomer";
        colCustomer.ReadOnly = true;
        // 
        // colNote
        // 
        colNote.FillWeight = 150F;
        colNote.HeaderText = "Chi tiết";
        colNote.MinimumWidth = 6;
        colNote.Name = "colNote";
        colNote.ReadOnly = true;
        // 
        // refund
        // 
        refund.BackColor = Color.FromArgb(37, 99, 235);
        refund.Cursor = Cursors.Hand;
        refund.FlatAppearance.BorderSize = 0;
        refund.FlatStyle = FlatStyle.Flat;
        refund.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        refund.ForeColor = Color.White;
        refund.Location = new Point(640, 450);
        refund.Name = "refund";
        refund.Size = new Size(230, 36);
        refund.TabIndex = 2;
        refund.Text = "Tạo khoản hoàn còn thiếu";
        refund.UseVisualStyleBackColor = false;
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
        close.Location = new Point(880, 450);
        close.Name = "close";
        close.Size = new Size(100, 36);
        close.TabIndex = 3;
        close.Text = "Đóng";
        close.UseVisualStyleBackColor = false;
        // 
        // IntegrityDetailModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = close;
        ClientSize = new Size(1000, 500);
        Controls.Add(note);
        Controls.Add(grid);
        Controls.Add(refund);
        Controls.Add(close);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "IntegrityDetailModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Vé ở suất đã hủy";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private Label note;
    private DataGridView grid;
    private Button refund;
    private Button close;
    private DataGridViewTextBoxColumn colOrder;
    private DataGridViewTextBoxColumn colTicket;
    private DataGridViewTextBoxColumn colShowtime;
    private DataGridViewTextBoxColumn colCustomer;
    private DataGridViewTextBoxColumn colNote;
}
