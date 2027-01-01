namespace Cinema.WinForms.Features.AuditoriumManagement;

partial class AuditoriumDialog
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
        checks = new FlowLayoutPanel();
        fields = new TableLayoutPanel();
        buttons = new FlowLayoutPanel();
        supports3D = new CheckBox();
        isActive = new CheckBox();
        lblCode = new Label();
        rowCode = new FlowLayoutPanel();
        lblName = new Label();
        name = new TextBox();
        lblRows = new Label();
        rowRows = new FlowLayoutPanel();
        lblColumns = new Label();
        rowColumns = new FlowLayoutPanel();
        lblVipFrom = new Label();
        rowVipFrom = new FlowLayoutPanel();
        lblVipTo = new Label();
        vipTo = new NumericUpDown();
        lblSweetboxRows = new Label();
        rowSweetboxRows = new FlowLayoutPanel();
        code = new TextBox();
        hintCode = new Label();
        rows = new NumericUpDown();
        hintRows = new Label();
        columns = new NumericUpDown();
        hintColumns = new Label();
        vipFrom = new NumericUpDown();
        hintVipFrom = new Label();
        sweetboxRows = new NumericUpDown();
        hintSweetboxRows = new Label();
        ok = new Button();
        cancel = new Button();
        checks.SuspendLayout();
        fields.SuspendLayout();
        rowCode.SuspendLayout();
        rowRows.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)rows).BeginInit();
        rowColumns.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)columns).BeginInit();
        rowVipFrom.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)vipFrom).BeginInit();
        ((System.ComponentModel.ISupportInitialize)vipTo).BeginInit();
        rowSweetboxRows.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)sweetboxRows).BeginInit();
        buttons.SuspendLayout();
        SuspendLayout();
        // 
        // supports3D
        // 
        supports3D.AutoSize = true;
        supports3D.Location = new Point(3, 9);
        supports3D.Name = "supports3D";
        supports3D.Size = new Size(142, 25);
        supports3D.TabIndex = 0;
        supports3D.Text = "Hỗ trợ chiếu 3D";
        // 
        // isActive
        // 
        isActive.AutoSize = true;
        isActive.Checked = true;
        isActive.CheckState = CheckState.Checked;
        isActive.Location = new Point(151, 9);
        isActive.Name = "isActive";
        isActive.Size = new Size(280, 25);
        isActive.TabIndex = 1;
        isActive.Text = "Đang hoạt động (bỏ tick = Bảo trì)";
        // 
        // checks
        // 
        checks.Controls.Add(supports3D);
        checks.Controls.Add(isActive);
        checks.Dock = DockStyle.Top;
        checks.Location = new Point(22, 291);
        checks.Name = "checks";
        checks.Padding = new Padding(0, 6, 0, 0);
        checks.Size = new Size(656, 34);
        checks.TabIndex = 0;
        // 
        // lblCode
        // 
        lblCode.AutoSize = true;
        lblCode.Font = new Font("Segoe UI", 9.5F);
        lblCode.ForeColor = Color.FromArgb(15, 23, 42);
        lblCode.Location = new Point(0, 10);
        lblCode.Margin = new Padding(0, 10, 12, 4);
        lblCode.Name = "lblCode";
        lblCode.Size = new Size(81, 21);
        lblCode.TabIndex = 0;
        lblCode.Text = "Mã phòng";
        lblCode.UseMnemonic = false;
        // 
        // code
        // 
        code.BackColor = Color.FromArgb(241, 245, 249);
        code.Location = new Point(0, 6);
        code.Margin = new Padding(0, 6, 0, 4);
        code.Name = "code";
        code.ReadOnly = true;
        code.Size = new Size(360, 29);
        code.TabIndex = 0;
        code.TabStop = false;
        code.Text = "P01";
        // 
        // hintCode
        // 
        hintCode.AutoSize = true;
        hintCode.Font = new Font("Segoe UI", 8.5F);
        hintCode.ForeColor = Color.FromArgb(100, 116, 139);
        hintCode.Location = new Point(368, 10);
        hintCode.Margin = new Padding(8, 10, 0, 0);
        hintCode.Name = "hintCode";
        hintCode.Size = new Size(53, 20);
        hintCode.TabIndex = 1;
        hintCode.Text = "tự sinh";
        // 
        // rowCode
        // 
        rowCode.AutoSize = true;
        rowCode.BackColor = Color.Transparent;
        rowCode.Controls.Add(code);
        rowCode.Controls.Add(hintCode);
        rowCode.Location = new Point(260, 0);
        rowCode.Margin = new Padding(0);
        rowCode.Name = "rowCode";
        rowCode.Size = new Size(396, 39);
        rowCode.TabIndex = 1;
        rowCode.WrapContents = false;
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Font = new Font("Segoe UI", 9.5F);
        lblName.ForeColor = Color.FromArgb(15, 23, 42);
        lblName.Location = new Point(0, 49);
        lblName.Margin = new Padding(0, 10, 12, 4);
        lblName.Name = "lblName";
        lblName.Size = new Size(82, 21);
        lblName.TabIndex = 2;
        lblName.Text = "Tên phòng";
        lblName.UseMnemonic = false;
        // 
        // name
        // 
        name.Font = new Font("Segoe UI", 9.5F);
        name.Location = new Point(260, 45);
        name.Margin = new Padding(0, 6, 0, 4);
        name.MaxLength = 100;
        name.Name = "name";
        name.PlaceholderText = "Tên phòng";
        name.Size = new Size(360, 29);
        name.TabIndex = 3;
        name.Text = "Phòng 01";
        // 
        // lblRows
        // 
        lblRows.AutoSize = true;
        lblRows.Font = new Font("Segoe UI", 9.5F);
        lblRows.ForeColor = Color.FromArgb(15, 23, 42);
        lblRows.Location = new Point(0, 88);
        lblRows.Margin = new Padding(0, 10, 12, 4);
        lblRows.Name = "lblRows";
        lblRows.Size = new Size(67, 21);
        lblRows.TabIndex = 4;
        lblRows.Text = "Số hàng";
        lblRows.UseMnemonic = false;
        // 
        // rows
        // 
        rows.Font = new Font("Segoe UI", 9.5F);
        rows.Location = new Point(0, 6);
        rows.Margin = new Padding(0, 6, 0, 4);
        rows.Maximum = new decimal(new int[] { 26, 0, 0, 0 });
        rows.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        rows.Name = "rows";
        rows.Size = new Size(140, 29);
        rows.TabIndex = 0;
        rows.TextAlign = HorizontalAlignment.Right;
        rows.ThousandsSeparator = true;
        rows.Value = new decimal(new int[] { 10, 0, 0, 0 });
        // 
        // hintRows
        // 
        hintRows.AutoSize = true;
        hintRows.Font = new Font("Segoe UI", 8.5F);
        hintRows.ForeColor = Color.FromArgb(100, 116, 139);
        hintRows.Location = new Point(148, 10);
        hintRows.Margin = new Padding(8, 10, 0, 0);
        hintRows.Name = "hintRows";
        hintRows.Size = new Size(135, 20);
        hintRows.TabIndex = 1;
        hintRows.Text = "A, B, C… (tối đa 26)";
        // 
        // rowRows
        // 
        rowRows.AutoSize = true;
        rowRows.BackColor = Color.Transparent;
        rowRows.Controls.Add(rows);
        rowRows.Controls.Add(hintRows);
        rowRows.Location = new Point(260, 78);
        rowRows.Margin = new Padding(0);
        rowRows.Name = "rowRows";
        rowRows.Size = new Size(283, 39);
        rowRows.TabIndex = 5;
        rowRows.WrapContents = false;
        // 
        // lblColumns
        // 
        lblColumns.AutoSize = true;
        lblColumns.Font = new Font("Segoe UI", 9.5F);
        lblColumns.ForeColor = Color.FromArgb(15, 23, 42);
        lblColumns.Location = new Point(0, 127);
        lblColumns.Margin = new Padding(0, 10, 12, 4);
        lblColumns.Name = "lblColumns";
        lblColumns.Size = new Size(53, 21);
        lblColumns.TabIndex = 6;
        lblColumns.Text = "Số cột";
        lblColumns.UseMnemonic = false;
        // 
        // columns
        // 
        columns.Font = new Font("Segoe UI", 9.5F);
        columns.Location = new Point(0, 6);
        columns.Margin = new Padding(0, 6, 0, 4);
        columns.Maximum = new decimal(new int[] { 40, 0, 0, 0 });
        columns.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        columns.Name = "columns";
        columns.Size = new Size(140, 29);
        columns.TabIndex = 0;
        columns.TextAlign = HorizontalAlignment.Right;
        columns.ThousandsSeparator = true;
        columns.Value = new decimal(new int[] { 12, 0, 0, 0 });
        // 
        // hintColumns
        // 
        hintColumns.AutoSize = true;
        hintColumns.Font = new Font("Segoe UI", 8.5F);
        hintColumns.ForeColor = Color.FromArgb(100, 116, 139);
        hintColumns.Location = new Point(148, 10);
        hintColumns.Margin = new Padding(8, 10, 0, 0);
        hintColumns.Name = "hintColumns";
        hintColumns.Size = new Size(68, 20);
        hintColumns.TabIndex = 1;
        hintColumns.Text = "tối đa 40";
        // 
        // rowColumns
        // 
        rowColumns.AutoSize = true;
        rowColumns.BackColor = Color.Transparent;
        rowColumns.Controls.Add(columns);
        rowColumns.Controls.Add(hintColumns);
        rowColumns.Location = new Point(260, 117);
        rowColumns.Margin = new Padding(0);
        rowColumns.Name = "rowColumns";
        rowColumns.Size = new Size(216, 39);
        rowColumns.TabIndex = 7;
        rowColumns.WrapContents = false;
        // 
        // lblVipFrom
        // 
        lblVipFrom.AutoSize = true;
        lblVipFrom.Font = new Font("Segoe UI", 9.5F);
        lblVipFrom.ForeColor = Color.FromArgb(15, 23, 42);
        lblVipFrom.Location = new Point(0, 166);
        lblVipFrom.Margin = new Padding(0, 10, 12, 4);
        lblVipFrom.Name = "lblVipFrom";
        lblVipFrom.Size = new Size(90, 21);
        lblVipFrom.TabIndex = 8;
        lblVipFrom.Text = "VIP từ hàng";
        lblVipFrom.UseMnemonic = false;
        // 
        // vipFrom
        // 
        vipFrom.Font = new Font("Segoe UI", 9.5F);
        vipFrom.Location = new Point(0, 6);
        vipFrom.Margin = new Padding(0, 6, 0, 4);
        vipFrom.Maximum = new decimal(new int[] { 9, 0, 0, 0 });
        vipFrom.Name = "vipFrom";
        vipFrom.Size = new Size(140, 29);
        vipFrom.TabIndex = 0;
        vipFrom.TextAlign = HorizontalAlignment.Right;
        vipFrom.ThousandsSeparator = true;
        vipFrom.Value = new decimal(new int[] { 4, 0, 0, 0 });
        // 
        // hintVipFrom
        // 
        hintVipFrom.AutoSize = true;
        hintVipFrom.Font = new Font("Segoe UI", 8.5F);
        hintVipFrom.ForeColor = Color.FromArgb(100, 116, 139);
        hintVipFrom.Location = new Point(148, 10);
        hintVipFrom.Margin = new Padding(8, 10, 0, 0);
        hintVipFrom.Name = "hintVipFrom";
        hintVipFrom.Size = new Size(121, 20);
        hintVipFrom.TabIndex = 1;
        hintVipFrom.Text = "0 = không có VIP";
        // 
        // rowVipFrom
        // 
        rowVipFrom.AutoSize = true;
        rowVipFrom.BackColor = Color.Transparent;
        rowVipFrom.Controls.Add(vipFrom);
        rowVipFrom.Controls.Add(hintVipFrom);
        rowVipFrom.Location = new Point(260, 156);
        rowVipFrom.Margin = new Padding(0);
        rowVipFrom.Name = "rowVipFrom";
        rowVipFrom.Size = new Size(269, 39);
        rowVipFrom.TabIndex = 9;
        rowVipFrom.WrapContents = false;
        // 
        // lblVipTo
        // 
        lblVipTo.AutoSize = true;
        lblVipTo.Font = new Font("Segoe UI", 9.5F);
        lblVipTo.ForeColor = Color.FromArgb(15, 23, 42);
        lblVipTo.Location = new Point(0, 205);
        lblVipTo.Margin = new Padding(0, 10, 12, 4);
        lblVipTo.Name = "lblVipTo";
        lblVipTo.Size = new Size(102, 21);
        lblVipTo.TabIndex = 10;
        lblVipTo.Text = "VIP đến hàng";
        lblVipTo.UseMnemonic = false;
        // 
        // vipTo
        // 
        vipTo.Font = new Font("Segoe UI", 9.5F);
        vipTo.Location = new Point(260, 201);
        vipTo.Margin = new Padding(0, 6, 0, 4);
        vipTo.Maximum = new decimal(new int[] { 9, 0, 0, 0 });
        vipTo.Minimum = new decimal(new int[] { 4, 0, 0, 0 });
        vipTo.Name = "vipTo";
        vipTo.Size = new Size(140, 29);
        vipTo.TabIndex = 11;
        vipTo.TextAlign = HorizontalAlignment.Right;
        vipTo.ThousandsSeparator = true;
        vipTo.Value = new decimal(new int[] { 8, 0, 0, 0 });
        // 
        // lblSweetboxRows
        // 
        lblSweetboxRows.AutoSize = true;
        lblSweetboxRows.Font = new Font("Segoe UI", 9.5F);
        lblSweetboxRows.ForeColor = Color.FromArgb(15, 23, 42);
        lblSweetboxRows.Location = new Point(0, 244);
        lblSweetboxRows.Margin = new Padding(0, 10, 12, 4);
        lblSweetboxRows.Name = "lblSweetboxRows";
        lblSweetboxRows.Size = new Size(170, 21);
        lblSweetboxRows.TabIndex = 12;
        lblSweetboxRows.Text = "Số hàng ghế đôi ở cuối";
        lblSweetboxRows.UseMnemonic = false;
        // 
        // sweetboxRows
        // 
        sweetboxRows.Font = new Font("Segoe UI", 9.5F);
        sweetboxRows.Location = new Point(0, 6);
        sweetboxRows.Margin = new Padding(0, 6, 0, 4);
        sweetboxRows.Maximum = new decimal(new int[] { 9, 0, 0, 0 });
        sweetboxRows.Name = "sweetboxRows";
        sweetboxRows.Size = new Size(140, 29);
        sweetboxRows.TabIndex = 0;
        sweetboxRows.TextAlign = HorizontalAlignment.Right;
        sweetboxRows.ThousandsSeparator = true;
        sweetboxRows.Value = new decimal(new int[] { 1, 0, 0, 0 });
        // 
        // hintSweetboxRows
        // 
        hintSweetboxRows.AutoSize = true;
        hintSweetboxRows.Font = new Font("Segoe UI", 8.5F);
        hintSweetboxRows.ForeColor = Color.FromArgb(100, 116, 139);
        hintSweetboxRows.Location = new Point(148, 10);
        hintSweetboxRows.Margin = new Padding(8, 10, 0, 0);
        hintSweetboxRows.Name = "hintSweetboxRows";
        hintSweetboxRows.Size = new Size(171, 20);
        hintSweetboxRows.TabIndex = 1;
        hintSweetboxRows.Text = "mỗi ghế đôi chiếm 2 cột";
        // 
        // rowSweetboxRows
        // 
        rowSweetboxRows.AutoSize = true;
        rowSweetboxRows.BackColor = Color.Transparent;
        rowSweetboxRows.Controls.Add(sweetboxRows);
        rowSweetboxRows.Controls.Add(hintSweetboxRows);
        rowSweetboxRows.Location = new Point(260, 234);
        rowSweetboxRows.Margin = new Padding(0);
        rowSweetboxRows.Name = "rowSweetboxRows";
        rowSweetboxRows.Size = new Size(319, 39);
        rowSweetboxRows.TabIndex = 13;
        rowSweetboxRows.WrapContents = false;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 2;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblCode, 0, 0);
        fields.Controls.Add(rowCode, 1, 0);
        fields.Controls.Add(lblName, 0, 1);
        fields.Controls.Add(name, 1, 1);
        fields.Controls.Add(lblRows, 0, 2);
        fields.Controls.Add(rowRows, 1, 2);
        fields.Controls.Add(lblColumns, 0, 3);
        fields.Controls.Add(rowColumns, 1, 3);
        fields.Controls.Add(lblVipFrom, 0, 4);
        fields.Controls.Add(rowVipFrom, 1, 4);
        fields.Controls.Add(lblVipTo, 0, 5);
        fields.Controls.Add(vipTo, 1, 5);
        fields.Controls.Add(lblSweetboxRows, 0, 6);
        fields.Controls.Add(rowSweetboxRows, 1, 6);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(22, 18);
        fields.Name = "fields";
        fields.RowCount = 7;
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.Size = new Size(656, 273);
        fields.TabIndex = 1;
        // 
        // ok
        // 
        ok.BackColor = Color.FromArgb(37, 99, 235);
        ok.Cursor = Cursors.Hand;
        ok.FlatAppearance.BorderSize = 0;
        ok.FlatStyle = FlatStyle.Flat;
        ok.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        ok.ForeColor = Color.White;
        ok.Location = new Point(538, 0);
        ok.Margin = new Padding(0, 0, 8, 0);
        ok.Name = "ok";
        ok.Size = new Size(110, 36);
        ok.TabIndex = 0;
        ok.Text = "Tạo phòng";
        ok.UseVisualStyleBackColor = false;
        // 
        // cancel
        // 
        cancel.BackColor = Color.White;
        cancel.Cursor = Cursors.Hand;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        cancel.FlatStyle = FlatStyle.Flat;
        cancel.Font = new Font("Segoe UI", 9F);
        cancel.ForeColor = Color.FromArgb(15, 23, 42);
        cancel.Location = new Point(440, 0);
        cancel.Margin = new Padding(0, 0, 8, 0);
        cancel.Name = "cancel";
        cancel.Size = new Size(90, 36);
        cancel.TabIndex = 1;
        cancel.Text = "Hủy";
        cancel.UseVisualStyleBackColor = false;
        // 
        // buttons
        // 
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        buttons.Dock = DockStyle.Bottom;
        buttons.FlowDirection = FlowDirection.RightToLeft;
        buttons.Location = new Point(22, 374);
        buttons.Name = "buttons";
        buttons.Size = new Size(656, 40);
        buttons.TabIndex = 2;
        // 
        // AuditoriumDialog
        // 
        AcceptButton = ok;
        BackColor = Color.White;
        CancelButton = cancel;
        ClientSize = new Size(700, 430);
        Controls.Add(checks);
        Controls.Add(fields);
        Controls.Add(buttons);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AuditoriumDialog";
        Padding = new Padding(22, 18, 22, 16);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Thêm phòng chiếu";
        checks.ResumeLayout(false);
        checks.PerformLayout();
        rowCode.ResumeLayout(false);
        rowCode.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)rows).EndInit();
        rowRows.ResumeLayout(false);
        rowRows.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)columns).EndInit();
        rowColumns.ResumeLayout(false);
        rowColumns.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)vipFrom).EndInit();
        rowVipFrom.ResumeLayout(false);
        rowVipFrom.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)vipTo).EndInit();
        ((System.ComponentModel.ISupportInitialize)sweetboxRows).EndInit();
        rowSweetboxRows.ResumeLayout(false);
        rowSweetboxRows.PerformLayout();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        buttons.ResumeLayout(false);
        buttons.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private FlowLayoutPanel checks;
    private TableLayoutPanel fields;
    private FlowLayoutPanel buttons;
    private CheckBox supports3D;
    private CheckBox isActive;
    private Label lblCode;
    private FlowLayoutPanel rowCode;
    private Label lblName;
    private TextBox name;
    private Label lblRows;
    private FlowLayoutPanel rowRows;
    private Label lblColumns;
    private FlowLayoutPanel rowColumns;
    private Label lblVipFrom;
    private FlowLayoutPanel rowVipFrom;
    private Label lblVipTo;
    private NumericUpDown vipTo;
    private Label lblSweetboxRows;
    private FlowLayoutPanel rowSweetboxRows;
    private TextBox code;
    private Label hintCode;
    private NumericUpDown rows;
    private Label hintRows;
    private NumericUpDown columns;
    private Label hintColumns;
    private NumericUpDown vipFrom;
    private Label hintVipFrom;
    private NumericUpDown sweetboxRows;
    private Label hintSweetboxRows;
    private Button ok;
    private Button cancel;
}
