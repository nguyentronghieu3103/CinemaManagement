namespace Cinema.WinForms.Features.Administration;

partial class VnpayReconciliationView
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
        card = new Panel();
        grid = new DataGridView();
        colChannel = new DataGridViewTextBoxColumn();
        colOrder = new DataGridViewTextBoxColumn();
        colCustomer = new DataGridViewTextBoxColumn();
        colPhone = new DataGridViewTextBoxColumn();
        colShowtime = new DataGridViewTextBoxColumn();
        colAmount = new DataGridViewTextBoxColumn();
        colState = new DataGridViewTextBoxColumn();
        colBank = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        reload = new Button();
        reference = new TextBox();
        note = new TextBox();
        positive = new Button();
        unpaid = new Button();
        Body.SuspendLayout();
        card.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        toolbar.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(card);
        Body.Size = new Size(1232, 513);
        // 
        // card
        // 
        card.BackColor = Color.White;
        card.Controls.Add(grid);
        card.Controls.Add(toolbar);
        card.Dock = DockStyle.Fill;
        card.Location = new Point(0, 0);
        card.Name = "card";
        card.Padding = new Padding(18, 16, 18, 16);
        card.Size = new Size(1232, 513);
        card.TabIndex = 0;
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colChannel, colOrder, colCustomer, colPhone, colShowtime, colAmount, colState, colBank });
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
        grid.Size = new Size(1196, 433);
        grid.TabIndex = 0;
        // 
        // colChannel
        // 
        colChannel.FillWeight = 45F;
        colChannel.HeaderText = "Kênh";
        colChannel.MinimumWidth = 6;
        colChannel.Name = "colChannel";
        colChannel.ReadOnly = true;
        // 
        // colOrder
        // 
        colOrder.FillWeight = 125F;
        colOrder.HeaderText = "Đơn hàng";
        colOrder.MinimumWidth = 6;
        colOrder.Name = "colOrder";
        colOrder.ReadOnly = true;
        // 
        // colCustomer
        // 
        colCustomer.FillWeight = 110F;
        colCustomer.HeaderText = "Khách";
        colCustomer.MinimumWidth = 6;
        colCustomer.Name = "colCustomer";
        colCustomer.ReadOnly = true;
        // 
        // colPhone
        // 
        colPhone.FillWeight = 80F;
        colPhone.HeaderText = "Điện thoại";
        colPhone.MinimumWidth = 6;
        colPhone.Name = "colPhone";
        colPhone.ReadOnly = true;
        // 
        // colShowtime
        // 
        colShowtime.FillWeight = 190F;
        colShowtime.HeaderText = "Suất chiếu";
        colShowtime.MinimumWidth = 6;
        colShowtime.Name = "colShowtime";
        colShowtime.ReadOnly = true;
        // 
        // colAmount
        // 
        colAmount.FillWeight = 70F;
        colAmount.HeaderText = "Số tiền";
        colAmount.MinimumWidth = 6;
        colAmount.Name = "colAmount";
        colAmount.ReadOnly = true;
        // 
        // colState
        // 
        colState.FillWeight = 90F;
        colState.HeaderText = "Trạng thái";
        colState.MinimumWidth = 6;
        colState.Name = "colState";
        colState.ReadOnly = true;
        // 
        // colBank
        // 
        colBank.FillWeight = 85F;
        colBank.HeaderText = "Mã VNPAY";
        colBank.MinimumWidth = 6;
        colBank.Name = "colBank";
        colBank.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(reload);
        toolbar.Controls.Add(reference);
        toolbar.Controls.Add(note);
        toolbar.Controls.Add(positive);
        toolbar.Controls.Add(unpaid);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(1196, 48);
        toolbar.TabIndex = 1;
        toolbar.WrapContents = false;
        // 
        // reload
        // 
        reload.BackColor = Color.FromArgb(37, 99, 235);
        reload.Cursor = Cursors.Hand;
        reload.FlatAppearance.BorderSize = 0;
        reload.FlatStyle = FlatStyle.Flat;
        reload.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        reload.ForeColor = Color.White;
        reload.Location = new Point(0, 0);
        reload.Margin = new Padding(0, 0, 8, 0);
        reload.Name = "reload";
        reload.Size = new Size(85, 36);
        reload.TabIndex = 0;
        reload.Text = "Tải lại";
        reload.UseVisualStyleBackColor = false;
        // 
        // reference
        // 
        reference.Location = new Point(96, 3);
        reference.MaxLength = 100;
        reference.Name = "reference";
        reference.PlaceholderText = "Mã hoàn (khi đã hoàn)";
        reference.Size = new Size(175, 29);
        reference.TabIndex = 1;
        // 
        // note
        // 
        note.Location = new Point(277, 3);
        note.MaxLength = 400;
        note.Name = "note";
        note.PlaceholderText = "Ghi chú đối soát";
        note.Size = new Size(220, 29);
        note.TabIndex = 2;
        // 
        // positive
        // 
        positive.BackColor = Color.FromArgb(37, 99, 235);
        positive.Cursor = Cursors.Hand;
        positive.FlatAppearance.BorderSize = 0;
        positive.FlatStyle = FlatStyle.Flat;
        positive.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        positive.ForeColor = Color.White;
        positive.Location = new Point(500, 0);
        positive.Margin = new Padding(0, 0, 8, 0);
        positive.Name = "positive";
        positive.Size = new Size(150, 36);
        positive.TabIndex = 3;
        positive.Text = "Ghi nhận đã hoàn";
        positive.UseVisualStyleBackColor = false;
        // 
        // unpaid
        // 
        unpaid.BackColor = Color.FromArgb(37, 99, 235);
        unpaid.Cursor = Cursors.Hand;
        unpaid.FlatAppearance.BorderSize = 0;
        unpaid.FlatStyle = FlatStyle.Flat;
        unpaid.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        unpaid.ForeColor = Color.White;
        unpaid.Location = new Point(658, 0);
        unpaid.Margin = new Padding(0, 0, 8, 0);
        unpaid.Name = "unpaid";
        unpaid.Size = new Size(150, 36);
        unpaid.TabIndex = 4;
        unpaid.Text = "Xác nhận chưa thu";
        unpaid.UseVisualStyleBackColor = false;
        // 
        // VnpayReconciliationView
        // 
        Name = "VnpayReconciliationView";
        PageTitle = "Đối soát VNPAY";
        Size = new Size(1232, 561);
        Body.ResumeLayout(false);
        card.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel card;
    private DataGridView grid;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colChannel;
    private DataGridViewTextBoxColumn colOrder;
    private DataGridViewTextBoxColumn colCustomer;
    private DataGridViewTextBoxColumn colPhone;
    private DataGridViewTextBoxColumn colShowtime;
    private DataGridViewTextBoxColumn colAmount;
    private DataGridViewTextBoxColumn colState;
    private DataGridViewTextBoxColumn colBank;
    private Button reload;
    private TextBox reference;
    private TextBox note;
    private Button positive;
    private Button unpaid;
}
