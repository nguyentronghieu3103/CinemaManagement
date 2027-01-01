namespace Cinema.WinForms.Features.Administration;

partial class SystemIntegrationsView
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
        colName = new DataGridViewTextBoxColumn();
        colState = new DataGridViewTextBoxColumn();
        colDetail = new DataGridViewTextBoxColumn();
        toolbar = new FlowLayoutPanel();
        check = new Button();
        summary = new Label();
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colName, colState, colDetail });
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
        // colName
        // 
        colName.FillWeight = 110F;
        colName.HeaderText = "Dịch vụ";
        colName.MinimumWidth = 6;
        colName.Name = "colName";
        colName.ReadOnly = true;
        // 
        // colState
        // 
        colState.FillWeight = 60F;
        colState.HeaderText = "Trạng thái";
        colState.MinimumWidth = 6;
        colState.Name = "colState";
        colState.ReadOnly = true;
        // 
        // colDetail
        // 
        colDetail.FillWeight = 220F;
        colDetail.HeaderText = "Chi tiết";
        colDetail.MinimumWidth = 6;
        colDetail.Name = "colDetail";
        colDetail.ReadOnly = true;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(check);
        toolbar.Controls.Add(summary);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(1196, 48);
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
        check.Size = new Size(140, 36);
        check.TabIndex = 0;
        check.Text = "Kiểm tra tất cả";
        check.UseVisualStyleBackColor = false;
        // 
        // summary
        // 
        summary.AutoSize = true;
        summary.Font = new Font("Segoe UI", 9.5F);
        summary.ForeColor = Color.FromArgb(100, 116, 139);
        summary.Location = new Point(156, 10);
        summary.Margin = new Padding(8, 10, 0, 0);
        summary.Name = "summary";
        summary.Size = new Size(0, 21);
        summary.TabIndex = 1;
        // 
        // SystemIntegrationsView
        // 
        Name = "SystemIntegrationsView";
        PageTitle = "Hệ thống & API ngoài";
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
    private DataGridViewTextBoxColumn colName;
    private DataGridViewTextBoxColumn colState;
    private DataGridViewTextBoxColumn colDetail;
    private Button check;
    private Label summary;
}
