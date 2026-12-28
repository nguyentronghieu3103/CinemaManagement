namespace Cinema.WinForms.Features.ShiftManagement;

partial class EditOpeningCashDialog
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
        layout = new TableLayoutPanel();
        lblCurrent = new Label();
        currentCash = new Label();
        lblAmount = new Label();
        amount = new NumericUpDown();
        actions = new FlowLayoutPanel();
        save = new Button();
        cancel = new Button();
        layout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)amount).BeginInit();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.Controls.Add(lblCurrent, 0, 0);
        layout.Controls.Add(currentCash, 1, 0);
        layout.Controls.Add(lblAmount, 0, 1);
        layout.Controls.Add(amount, 1, 1);
        layout.Controls.Add(actions, 0, 2);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.Padding = new Padding(12);
        layout.RowCount = 3;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Size = new Size(420, 150);
        layout.TabIndex = 0;
        // 
        // lblCurrent
        // 
        lblCurrent.Dock = DockStyle.Fill;
        lblCurrent.Location = new Point(15, 12);
        lblCurrent.Name = "lblCurrent";
        lblCurrent.Size = new Size(144, 36);
        lblCurrent.TabIndex = 0;
        lblCurrent.Text = "Đang ghi";
        lblCurrent.TextAlign = ContentAlignment.MiddleLeft;
        lblCurrent.UseMnemonic = false;
        // 
        // currentCash
        // 
        currentCash.Dock = DockStyle.Fill;
        currentCash.Location = new Point(165, 12);
        currentCash.Name = "currentCash";
        currentCash.Size = new Size(240, 36);
        currentCash.TabIndex = 1;
        currentCash.Text = "0 đ";
        currentCash.TextAlign = ContentAlignment.MiddleLeft;
        currentCash.UseMnemonic = false;
        // 
        // lblAmount
        // 
        lblAmount.Dock = DockStyle.Fill;
        lblAmount.Location = new Point(15, 48);
        lblAmount.Name = "lblAmount";
        lblAmount.Size = new Size(144, 36);
        lblAmount.TabIndex = 2;
        lblAmount.Text = "Quỹ đúng (đ)";
        lblAmount.TextAlign = ContentAlignment.MiddleLeft;
        lblAmount.UseMnemonic = false;
        // 
        // amount
        // 
        amount.AccessibleName = "Quỹ đầu ca đúng";
        amount.Dock = DockStyle.Fill;
        amount.Location = new Point(165, 51);
        amount.Maximum = new decimal(new int[] { -1981284353, -1966660860, 0, 0 });
        amount.Name = "amount";
        amount.Size = new Size(240, 27);
        amount.TabIndex = 3;
        amount.ThousandsSeparator = true;
        // 
        // actions
        // 
        layout.SetColumnSpan(actions, 2);
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        actions.Dock = DockStyle.Fill;
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Location = new Point(15, 87);
        actions.Name = "actions";
        actions.Size = new Size(390, 48);
        actions.TabIndex = 4;
        // 
        // save
        // 
        save.AutoSize = true;
        save.Location = new Point(312, 3);
        save.Name = "save";
        save.Size = new Size(75, 30);
        save.TabIndex = 0;
        save.Text = "Lưu";
        // 
        // cancel
        // 
        cancel.AutoSize = true;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Location = new Point(231, 3);
        cancel.Name = "cancel";
        cancel.Size = new Size(75, 30);
        cancel.TabIndex = 1;
        cancel.Text = "Quay lại";
        // 
        // EditOpeningCashDialog
        // 
        AcceptButton = save;
        CancelButton = cancel;
        ClientSize = new Size(420, 150);
        Controls.Add(layout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "EditOpeningCashDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Sửa quỹ đầu ca";
        layout.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)amount).EndInit();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel layout;
    private Label lblCurrent;
    private Label currentCash;
    private Label lblAmount;
    private NumericUpDown amount;
    private FlowLayoutPanel actions;
    private Button save;
    private Button cancel;
}
