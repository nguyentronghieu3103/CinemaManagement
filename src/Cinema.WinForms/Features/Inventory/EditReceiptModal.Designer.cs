namespace Cinema.WinForms.Features.Inventory;

partial class EditReceiptModal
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
        info = new Label();
        lblQuantity = new Label();
        quantity = new NumericUpDown();
        lblUnitCost = new Label();
        unitCost = new NumericUpDown();
        total = new Label();
        lblReason = new Label();
        reason = new TextBox();
        note = new Label();
        save = new Button();
        back = new Button();
        ((System.ComponentModel.ISupportInitialize)quantity).BeginInit();
        ((System.ComponentModel.ISupportInitialize)unitCost).BeginInit();
        SuspendLayout();
        // 
        // info
        // 
        info.Location = new Point(20, 16);
        info.Name = "info";
        info.Size = new Size(420, 48);
        info.TabIndex = 0;
        info.Text = "Bắp rang";
        // 
        // lblQuantity
        // 
        lblQuantity.Location = new Point(20, 70);
        lblQuantity.Name = "lblQuantity";
        lblQuantity.Size = new Size(420, 22);
        lblQuantity.TabIndex = 1;
        lblQuantity.Text = "Số lượng đúng:";
        // 
        // quantity
        // 
        quantity.Location = new Point(20, 94);
        quantity.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        quantity.Name = "quantity";
        quantity.Size = new Size(420, 29);
        quantity.TabIndex = 2;
        quantity.ThousandsSeparator = true;
        // 
        // lblUnitCost
        // 
        lblUnitCost.Location = new Point(20, 130);
        lblUnitCost.Name = "lblUnitCost";
        lblUnitCost.Size = new Size(420, 22);
        lblUnitCost.TabIndex = 3;
        lblUnitCost.Text = "Giá nhập đúng (đ / phần):";
        // 
        // unitCost
        // 
        unitCost.Location = new Point(20, 154);
        unitCost.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
        unitCost.Name = "unitCost";
        unitCost.Size = new Size(420, 29);
        unitCost.TabIndex = 4;
        unitCost.ThousandsSeparator = true;
        // 
        // total
        // 
        total.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        total.Location = new Point(20, 190);
        total.Name = "total";
        total.Size = new Size(420, 26);
        total.TabIndex = 5;
        total.Text = "Tiền nhập: 0 đ → 0 đ";
        // 
        // lblReason
        // 
        lblReason.Location = new Point(20, 222);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(420, 22);
        lblReason.TabIndex = 6;
        lblReason.Text = "Lý do:";
        // 
        // reason
        // 
        reason.Location = new Point(20, 246);
        reason.MaxLength = 200;
        reason.Name = "reason";
        reason.PlaceholderText = "Ví dụ: nhập nhầm 1000 thay vì 100";
        reason.Size = new Size(420, 29);
        reason.TabIndex = 7;
        // 
        // note
        // 
        note.ForeColor = Color.FromArgb(100, 116, 139);
        note.Location = new Point(20, 280);
        note.Name = "note";
        note.Size = new Size(420, 44);
        note.TabIndex = 8;
        note.Text = "Tồn kho và tiền nhập sẽ đổi theo. Nhập số lượng 0 để hủy hẳn dòng này.";
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(37, 99, 235);
        save.Cursor = Cursors.Hand;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(190, 334);
        save.Name = "save";
        save.Size = new Size(120, 36);
        save.TabIndex = 9;
        save.Text = "Lưu phiếu";
        save.UseVisualStyleBackColor = false;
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
        back.Location = new Point(320, 334);
        back.Name = "back";
        back.Size = new Size(120, 36);
        back.TabIndex = 10;
        back.Text = "Hủy thao tác";
        back.UseVisualStyleBackColor = false;
        // 
        // EditReceiptModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = back;
        ClientSize = new Size(460, 386);
        Controls.Add(info);
        Controls.Add(lblQuantity);
        Controls.Add(quantity);
        Controls.Add(lblUnitCost);
        Controls.Add(unitCost);
        Controls.Add(total);
        Controls.Add(lblReason);
        Controls.Add(reason);
        Controls.Add(note);
        Controls.Add(save);
        Controls.Add(back);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "EditReceiptModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Sửa phiếu nhập";
        ((System.ComponentModel.ISupportInitialize)quantity).EndInit();
        ((System.ComponentModel.ISupportInitialize)unitCost).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label info;
    private Label lblQuantity;
    private NumericUpDown quantity;
    private Label lblUnitCost;
    private NumericUpDown unitCost;
    private Label total;
    private Label lblReason;
    private TextBox reason;
    private Label note;
    private Button save;
    private Button back;
}
