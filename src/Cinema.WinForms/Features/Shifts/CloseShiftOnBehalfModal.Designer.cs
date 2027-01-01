namespace Cinema.WinForms.Features.Shifts;

partial class CloseShiftOnBehalfModal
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
        lblQty500000 = new Label();
        qty500000 = new NumericUpDown();
        lblQty200000 = new Label();
        qty200000 = new NumericUpDown();
        lblQty100000 = new Label();
        qty100000 = new NumericUpDown();
        lblQty50000 = new Label();
        qty50000 = new NumericUpDown();
        lblQty20000 = new Label();
        qty20000 = new NumericUpDown();
        lblQty10000 = new Label();
        qty10000 = new NumericUpDown();
        lblQty5000 = new Label();
        qty5000 = new NumericUpDown();
        lblQty2000 = new Label();
        qty2000 = new NumericUpDown();
        lblQty1000 = new Label();
        qty1000 = new NumericUpDown();
        result = new Label();
        lblReason = new Label();
        reason = new TextBox();
        note = new Label();
        confirm = new Button();
        back = new Button();
        ((System.ComponentModel.ISupportInitialize)qty500000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty200000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty100000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty50000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty20000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty10000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty5000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty2000).BeginInit();
        ((System.ComponentModel.ISupportInitialize)qty1000).BeginInit();
        SuspendLayout();
        // 
        // info
        // 
        info.Location = new Point(20, 10);
        info.Name = "info";
        info.Size = new Size(520, 72);
        info.TabIndex = 0;
        info.Text = "Ca sáng · QUAY-01 · mở lúc 08:00 28/12/2026\nĐầu ca 500.000 đ + thu 200.000 đ − hoàn 0 đ\nTiền mặt phải có: 700.000 đ";
        // 
        // lblQty500000
        // 
        lblQty500000.AutoSize = true;
        lblQty500000.Location = new Point(20, 88);
        lblQty500000.Name = "lblQty500000";
        lblQty500000.Size = new Size(121, 21);
        lblQty500000.TabIndex = 1;
        lblQty500000.Text = "Số tờ 500.000 đ";
        // 
        // qty500000
        // 
        qty500000.Location = new Point(20, 110);
        qty500000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty500000.Name = "qty500000";
        qty500000.Size = new Size(160, 29);
        qty500000.TabIndex = 0;
        qty500000.ThousandsSeparator = true;
        // 
        // lblQty200000
        // 
        lblQty200000.AutoSize = true;
        lblQty200000.Location = new Point(198, 88);
        lblQty200000.Name = "lblQty200000";
        lblQty200000.Size = new Size(121, 21);
        lblQty200000.TabIndex = 2;
        lblQty200000.Text = "Số tờ 200.000 đ";
        // 
        // qty200000
        // 
        qty200000.Location = new Point(198, 110);
        qty200000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty200000.Name = "qty200000";
        qty200000.Size = new Size(160, 29);
        qty200000.TabIndex = 1;
        qty200000.ThousandsSeparator = true;
        // 
        // lblQty100000
        // 
        lblQty100000.AutoSize = true;
        lblQty100000.Location = new Point(376, 88);
        lblQty100000.Name = "lblQty100000";
        lblQty100000.Size = new Size(121, 21);
        lblQty100000.TabIndex = 3;
        lblQty100000.Text = "Số tờ 100.000 đ";
        // 
        // qty100000
        // 
        qty100000.Location = new Point(376, 110);
        qty100000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty100000.Name = "qty100000";
        qty100000.Size = new Size(160, 29);
        qty100000.TabIndex = 2;
        qty100000.ThousandsSeparator = true;
        // 
        // lblQty50000
        // 
        lblQty50000.AutoSize = true;
        lblQty50000.Location = new Point(20, 154);
        lblQty50000.Name = "lblQty50000";
        lblQty50000.Size = new Size(112, 21);
        lblQty50000.TabIndex = 4;
        lblQty50000.Text = "Số tờ 50.000 đ";
        // 
        // qty50000
        // 
        qty50000.Location = new Point(20, 176);
        qty50000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty50000.Name = "qty50000";
        qty50000.Size = new Size(160, 29);
        qty50000.TabIndex = 3;
        qty50000.ThousandsSeparator = true;
        // 
        // lblQty20000
        // 
        lblQty20000.AutoSize = true;
        lblQty20000.Location = new Point(198, 154);
        lblQty20000.Name = "lblQty20000";
        lblQty20000.Size = new Size(112, 21);
        lblQty20000.TabIndex = 5;
        lblQty20000.Text = "Số tờ 20.000 đ";
        // 
        // qty20000
        // 
        qty20000.Location = new Point(198, 176);
        qty20000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty20000.Name = "qty20000";
        qty20000.Size = new Size(160, 29);
        qty20000.TabIndex = 4;
        qty20000.ThousandsSeparator = true;
        // 
        // lblQty10000
        // 
        lblQty10000.AutoSize = true;
        lblQty10000.Location = new Point(376, 154);
        lblQty10000.Name = "lblQty10000";
        lblQty10000.Size = new Size(112, 21);
        lblQty10000.TabIndex = 6;
        lblQty10000.Text = "Số tờ 10.000 đ";
        // 
        // qty10000
        // 
        qty10000.Location = new Point(376, 176);
        qty10000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty10000.Name = "qty10000";
        qty10000.Size = new Size(160, 29);
        qty10000.TabIndex = 5;
        qty10000.ThousandsSeparator = true;
        // 
        // lblQty5000
        // 
        lblQty5000.AutoSize = true;
        lblQty5000.Location = new Point(20, 220);
        lblQty5000.Name = "lblQty5000";
        lblQty5000.Size = new Size(103, 21);
        lblQty5000.TabIndex = 7;
        lblQty5000.Text = "Số tờ 5.000 đ";
        // 
        // qty5000
        // 
        qty5000.Location = new Point(20, 242);
        qty5000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty5000.Name = "qty5000";
        qty5000.Size = new Size(160, 29);
        qty5000.TabIndex = 6;
        qty5000.ThousandsSeparator = true;
        // 
        // lblQty2000
        // 
        lblQty2000.AutoSize = true;
        lblQty2000.Location = new Point(198, 220);
        lblQty2000.Name = "lblQty2000";
        lblQty2000.Size = new Size(103, 21);
        lblQty2000.TabIndex = 8;
        lblQty2000.Text = "Số tờ 2.000 đ";
        // 
        // qty2000
        // 
        qty2000.Location = new Point(198, 242);
        qty2000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty2000.Name = "qty2000";
        qty2000.Size = new Size(160, 29);
        qty2000.TabIndex = 7;
        qty2000.ThousandsSeparator = true;
        // 
        // lblQty1000
        // 
        lblQty1000.AutoSize = true;
        lblQty1000.Location = new Point(376, 220);
        lblQty1000.Name = "lblQty1000";
        lblQty1000.Size = new Size(103, 21);
        lblQty1000.TabIndex = 9;
        lblQty1000.Text = "Số tờ 1.000 đ";
        // 
        // qty1000
        // 
        qty1000.Location = new Point(376, 242);
        qty1000.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        qty1000.Name = "qty1000";
        qty1000.Size = new Size(160, 29);
        qty1000.TabIndex = 8;
        qty1000.ThousandsSeparator = true;
        // 
        // result
        // 
        result.AutoSize = true;
        result.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        result.ForeColor = Color.FromArgb(220, 38, 38);
        result.Location = new Point(20, 294);
        result.Name = "result";
        result.Size = new Size(267, 23);
        result.TabIndex = 10;
        result.Text = "Đếm được 0 đ · thiếu 700.000 đ";
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(20, 330);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(112, 21);
        lblReason.TabIndex = 11;
        lblReason.Text = "Lý do đóng hộ:";
        // 
        // reason
        // 
        reason.Location = new Point(20, 352);
        reason.MaxLength = 500;
        reason.Name = "reason";
        reason.PlaceholderText = "Ví dụ: nhân viên về quên bàn giao ca";
        reason.Size = new Size(520, 29);
        reason.TabIndex = 20;
        // 
        // note
        // 
        note.ForeColor = Color.FromArgb(100, 116, 139);
        note.Location = new Point(20, 388);
        note.Name = "note";
        note.Size = new Size(520, 44);
        note.TabIndex = 21;
        note.Text = "Ca sẽ được đối soát xong ngay và không mở lại được. Nhân viên thấy lý do và chênh lệch, và việc này được ghi vào nhật ký.";
        // 
        // confirm
        // 
        confirm.BackColor = Color.White;
        confirm.Cursor = Cursors.Hand;
        confirm.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        confirm.FlatStyle = FlatStyle.Flat;
        confirm.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        confirm.ForeColor = Color.FromArgb(220, 38, 38);
        confirm.Location = new Point(290, 446);
        confirm.Name = "confirm";
        confirm.Size = new Size(130, 36);
        confirm.TabIndex = 21;
        confirm.Text = "Đóng ca hộ";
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
        back.Location = new Point(430, 446);
        back.Name = "back";
        back.Size = new Size(110, 36);
        back.TabIndex = 22;
        back.Text = "Hủy thao tác";
        back.UseVisualStyleBackColor = false;
        // 
        // CloseShiftOnBehalfModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = back;
        ClientSize = new Size(560, 500);
        Controls.Add(info);
        Controls.Add(lblQty500000);
        Controls.Add(qty500000);
        Controls.Add(lblQty200000);
        Controls.Add(qty200000);
        Controls.Add(lblQty100000);
        Controls.Add(qty100000);
        Controls.Add(lblQty50000);
        Controls.Add(qty50000);
        Controls.Add(lblQty20000);
        Controls.Add(qty20000);
        Controls.Add(lblQty10000);
        Controls.Add(qty10000);
        Controls.Add(lblQty5000);
        Controls.Add(qty5000);
        Controls.Add(lblQty2000);
        Controls.Add(qty2000);
        Controls.Add(lblQty1000);
        Controls.Add(qty1000);
        Controls.Add(result);
        Controls.Add(lblReason);
        Controls.Add(reason);
        Controls.Add(note);
        Controls.Add(confirm);
        Controls.Add(back);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "CloseShiftOnBehalfModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Đóng ca hộ - Nhân viên";
        ((System.ComponentModel.ISupportInitialize)qty500000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty200000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty100000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty50000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty20000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty10000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty5000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty2000).EndInit();
        ((System.ComponentModel.ISupportInitialize)qty1000).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label info;
    private Label lblQty500000;
    private NumericUpDown qty500000;
    private Label lblQty200000;
    private NumericUpDown qty200000;
    private Label lblQty100000;
    private NumericUpDown qty100000;
    private Label lblQty50000;
    private NumericUpDown qty50000;
    private Label lblQty20000;
    private NumericUpDown qty20000;
    private Label lblQty10000;
    private NumericUpDown qty10000;
    private Label lblQty5000;
    private NumericUpDown qty5000;
    private Label lblQty2000;
    private NumericUpDown qty2000;
    private Label lblQty1000;
    private NumericUpDown qty1000;
    private Label result;
    private Label lblReason;
    private TextBox reason;
    private Label note;
    private Button confirm;
    private Button back;
}
