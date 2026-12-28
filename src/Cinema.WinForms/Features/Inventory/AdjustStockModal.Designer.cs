namespace Cinema.WinForms.Features.Inventory;

partial class AdjustStockModal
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
        current = new Label();
        lblActual = new Label();
        actual = new NumericUpDown();
        difference = new Label();
        lblKind = new Label();
        wrongReceipt = new RadioButton();
        receipts = new ComboBox();
        realLoss = new RadioButton();
        money = new Label();
        lblReason = new Label();
        reason = new TextBox();
        note = new Label();
        save = new Button();
        back = new Button();
        ((System.ComponentModel.ISupportInitialize)actual).BeginInit();
        SuspendLayout();
        // 
        // current
        // 
        current.Location = new Point(20, 16);
        current.Name = "current";
        current.Size = new Size(420, 24);
        current.TabIndex = 0;
        current.Text = "Tồn trên hệ thống: 0";
        // 
        // lblActual
        // 
        lblActual.Location = new Point(20, 48);
        lblActual.Name = "lblActual";
        lblActual.Size = new Size(420, 22);
        lblActual.TabIndex = 1;
        lblActual.Text = "Số đếm thực tế:";
        // 
        // actual
        // 
        actual.Location = new Point(20, 72);
        actual.Maximum = new decimal(new int[] { 10000000, 0, 0, 0 });
        actual.Name = "actual";
        actual.Size = new Size(420, 29);
        actual.TabIndex = 2;
        actual.ThousandsSeparator = true;
        // 
        // difference
        // 
        difference.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        difference.ForeColor = Color.FromArgb(100, 116, 139);
        difference.Location = new Point(20, 106);
        difference.Name = "difference";
        difference.Size = new Size(420, 26);
        difference.TabIndex = 3;
        difference.Text = "Chưa có chênh lệch";
        // 
        // lblKind
        // 
        lblKind.Location = new Point(20, 138);
        lblKind.Name = "lblKind";
        lblKind.Size = new Size(420, 22);
        lblKind.TabIndex = 4;
        lblKind.Text = "Vì sao số tồn bị sai?";
        // 
        // wrongReceipt
        // 
        wrongReceipt.Enabled = false;
        wrongReceipt.Location = new Point(20, 162);
        wrongReceipt.Name = "wrongReceipt";
        wrongReceipt.Size = new Size(420, 26);
        wrongReceipt.TabIndex = 5;
        wrongReceipt.Text = "Nhập nhầm phiếu (sửa cả số lượng và tiền nhập)";
        wrongReceipt.UseVisualStyleBackColor = true;
        // 
        // receipts
        // 
        receipts.DropDownStyle = ComboBoxStyle.DropDownList;
        receipts.Enabled = false;
        receipts.Location = new Point(40, 190);
        receipts.Name = "receipts";
        receipts.Size = new Size(400, 29);
        receipts.TabIndex = 6;
        // 
        // realLoss
        // 
        realLoss.Location = new Point(20, 224);
        realLoss.Name = "realLoss";
        realLoss.Size = new Size(420, 26);
        realLoss.TabIndex = 7;
        realLoss.Text = "Hàng hỏng, mất hoặc đếm lại (tiền nhập giữ nguyên)";
        realLoss.UseVisualStyleBackColor = true;
        // 
        // money
        // 
        money.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        money.Location = new Point(20, 256);
        money.Name = "money";
        money.Size = new Size(420, 60);
        money.TabIndex = 8;
        money.Text = "Chọn một lý do ở trên.";
        // 
        // lblReason
        // 
        lblReason.Location = new Point(20, 320);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(420, 22);
        lblReason.TabIndex = 9;
        lblReason.Text = "Lý do:";
        // 
        // reason
        // 
        reason.Location = new Point(20, 344);
        reason.MaxLength = 200;
        reason.Name = "reason";
        reason.PlaceholderText = "Ví dụ: nhập nhầm 1000 thay vì 100";
        reason.Size = new Size(420, 29);
        reason.TabIndex = 10;
        // 
        // note
        // 
        note.ForeColor = Color.FromArgb(100, 116, 139);
        note.Location = new Point(20, 378);
        note.Name = "note";
        note.Size = new Size(420, 44);
        note.TabIndex = 11;
        note.Text = "Số này áp dụng cho cả quầy và web. Lần sửa được lưu trong Lịch Sử Kho.";
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(37, 99, 235);
        save.Cursor = Cursors.Hand;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(190, 432);
        save.Name = "save";
        save.Size = new Size(120, 36);
        save.TabIndex = 12;
        save.Text = "Lưu số tồn";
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
        back.Location = new Point(320, 432);
        back.Name = "back";
        back.Size = new Size(120, 36);
        back.TabIndex = 13;
        back.Text = "Hủy thao tác";
        back.UseVisualStyleBackColor = false;
        // 
        // AdjustStockModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = back;
        ClientSize = new Size(460, 484);
        Controls.Add(current);
        Controls.Add(lblActual);
        Controls.Add(actual);
        Controls.Add(difference);
        Controls.Add(lblKind);
        Controls.Add(wrongReceipt);
        Controls.Add(receipts);
        Controls.Add(realLoss);
        Controls.Add(money);
        Controls.Add(lblReason);
        Controls.Add(reason);
        Controls.Add(note);
        Controls.Add(save);
        Controls.Add(back);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AdjustStockModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Điều chỉnh tồn - Bắp rang";
        ((System.ComponentModel.ISupportInitialize)actual).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label current;
    private Label lblActual;
    private NumericUpDown actual;
    private Label difference;
    private Label lblKind;
    private RadioButton wrongReceipt;
    private ComboBox receipts;
    private RadioButton realLoss;
    private Label money;
    private Label lblReason;
    private TextBox reason;
    private Label note;
    private Button save;
    private Button back;
}
