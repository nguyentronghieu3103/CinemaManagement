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
        current.Size = new Size(380, 24);
        current.TabIndex = 0;
        current.Text = "Tồn trên hệ thống: 0";
        // 
        // lblActual
        // 
        lblActual.Location = new Point(20, 48);
        lblActual.Name = "lblActual";
        lblActual.Size = new Size(380, 22);
        lblActual.TabIndex = 1;
        lblActual.Text = "Số đếm thực tế:";
        // 
        // actual
        // 
        actual.Location = new Point(20, 72);
        actual.Maximum = new decimal(new int[] { 10000000, 0, 0, 0 });
        actual.Name = "actual";
        actual.Size = new Size(380, 29);
        actual.TabIndex = 2;
        actual.ThousandsSeparator = true;
        // 
        // difference
        // 
        difference.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        difference.ForeColor = Color.FromArgb(100, 116, 139);
        difference.Location = new Point(20, 106);
        difference.Name = "difference";
        difference.Size = new Size(380, 26);
        difference.TabIndex = 3;
        difference.Text = "Chưa có chênh lệch";
        // 
        // lblReason
        // 
        lblReason.Location = new Point(20, 138);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(380, 22);
        lblReason.TabIndex = 4;
        lblReason.Text = "Lý do:";
        // 
        // reason
        // 
        reason.Location = new Point(20, 162);
        reason.MaxLength = 400;
        reason.Name = "reason";
        reason.PlaceholderText = "Ví dụ: nhập nhầm 1000 thay vì 100";
        reason.Size = new Size(380, 29);
        reason.TabIndex = 5;
        // 
        // note
        // 
        note.ForeColor = Color.FromArgb(100, 116, 139);
        note.Location = new Point(20, 196);
        note.Name = "note";
        note.Size = new Size(380, 44);
        note.TabIndex = 6;
        note.Text = "Số này áp dụng cho cả quầy và web. Lần điều chỉnh được lưu trong Lịch Sử Kho.";
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(37, 99, 235);
        save.Cursor = Cursors.Hand;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(150, 254);
        save.Name = "save";
        save.Size = new Size(120, 36);
        save.TabIndex = 7;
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
        back.Location = new Point(280, 254);
        back.Name = "back";
        back.Size = new Size(120, 36);
        back.TabIndex = 8;
        back.Text = "Hủy thao tác";
        back.UseVisualStyleBackColor = false;
        // 
        // AdjustStockModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = back;
        ClientSize = new Size(420, 306);
        Controls.Add(current);
        Controls.Add(lblActual);
        Controls.Add(actual);
        Controls.Add(difference);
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
    private Label lblReason;
    private TextBox reason;
    private Label note;
    private Button save;
    private Button back;
}
