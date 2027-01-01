namespace Cinema.WinForms.Features.Accounts;

partial class EmployeePermissionsView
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
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(EmployeePermissionsView));
        card = new Panel();
        grid = new DataGridView();
        colFeature = new DataGridViewTextBoxColumn();
        colView = new DataGridViewCheckBoxColumn();
        colCreate = new DataGridViewCheckBoxColumn();
        colEdit = new DataGridViewCheckBoxColumn();
        gridGap = new Panel();
        lblHint = new Label();
        saveGap = new Panel();
        save = new Button();
        Body.SuspendLayout();
        card.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(card);
        Body.Size = new Size(1232, 543);
        // 
        // card
        // 
        card.BackColor = Color.White;
        card.Controls.Add(grid);
        card.Controls.Add(gridGap);
        card.Controls.Add(lblHint);
        card.Controls.Add(saveGap);
        card.Controls.Add(save);
        card.Dock = DockStyle.Fill;
        card.Location = new Point(0, 0);
        card.Name = "card";
        card.Padding = new Padding(18, 16, 18, 16);
        card.Size = new Size(1232, 543);
        card.TabIndex = 0;
        // 
        // grid
        // 
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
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
        grid.Columns.AddRange(new DataGridViewColumn[] { colFeature, colView, colCreate, colEdit });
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
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(18, 72);
        grid.Name = "grid";
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 51;
        grid.RowTemplate.Height = 36;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        grid.Size = new Size(1196, 401);
        grid.TabIndex = 0;
        // 
        // colFeature
        // 
        colFeature.FillWeight = 220F;
        colFeature.HeaderText = "Chức năng";
        colFeature.MinimumWidth = 6;
        colFeature.Name = "colFeature";
        colFeature.ReadOnly = true;
        // 
        // colView
        // 
        colView.FillWeight = 70F;
        colView.HeaderText = "Xem";
        colView.MinimumWidth = 6;
        colView.Name = "colView";
        // 
        // colCreate
        // 
        colCreate.FillWeight = 70F;
        colCreate.HeaderText = "Thêm";
        colCreate.MinimumWidth = 6;
        colCreate.Name = "colCreate";
        // 
        // colEdit
        // 
        colEdit.FillWeight = 70F;
        colEdit.HeaderText = "Sửa";
        colEdit.MinimumWidth = 6;
        colEdit.Name = "colEdit";
        // 
        // gridGap
        // 
        gridGap.BackColor = Color.Transparent;
        gridGap.Dock = DockStyle.Top;
        gridGap.Location = new Point(18, 64);
        gridGap.Name = "gridGap";
        gridGap.Size = new Size(1196, 8);
        gridGap.TabIndex = 1;
        // 
        // lblHint
        // 
        lblHint.BackColor = Color.FromArgb(239, 246, 255);
        lblHint.Dock = DockStyle.Top;
        lblHint.Font = new Font("Segoe UI", 8.5F);
        lblHint.ForeColor = Color.FromArgb(30, 64, 175);
        lblHint.Location = new Point(18, 16);
        lblHint.Margin = new Padding(0, 0, 0, 8);
        lblHint.Name = "lblHint";
        lblHint.Padding = new Padding(10, 6, 10, 6);
        lblHint.Size = new Size(1196, 56);
        lblHint.TabIndex = 2;
        lblHint.Text = resources.GetString("lblHint.Text");
        lblHint.UseMnemonic = false;
        // 
        // saveGap
        // 
        saveGap.BackColor = Color.Transparent;
        saveGap.Dock = DockStyle.Bottom;
        saveGap.Location = new Point(18, 473);
        saveGap.Name = "saveGap";
        saveGap.Size = new Size(1196, 12);
        saveGap.TabIndex = 4;
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(22, 163, 74);
        save.Cursor = Cursors.Hand;
        save.Dock = DockStyle.Bottom;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(18, 485);
        save.Name = "save";
        save.Size = new Size(1196, 42);
        save.TabIndex = 5;
        save.Text = "LƯU PHÂN QUYỀN (F2)";
        save.UseVisualStyleBackColor = false;
        // 
        // EmployeePermissionsView
        // 
        Name = "EmployeePermissionsView";
        PageTitle = "Phân quyền nhân viên";
        Size = new Size(1232, 591);
        Body.ResumeLayout(false);
        card.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private Panel card;
    private DataGridView grid;
    private Panel gridGap;
    private Label lblHint;
    private Panel saveGap;
    private Button save;
    private DataGridViewTextBoxColumn colFeature;
    private DataGridViewCheckBoxColumn colView;
    private DataGridViewCheckBoxColumn colCreate;
    private DataGridViewCheckBoxColumn colEdit;
}
