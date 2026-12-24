using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    partial class EditFnBPriceModal
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblCategory;
        private System.Windows.Forms.ComboBox cboCategory;
        private System.Windows.Forms.CheckBox chkOnline;
        private System.Windows.Forms.Label lblBasePrice;
        private System.Windows.Forms.NumericUpDown numBasePrice;
        private System.Windows.Forms.Label lblDiscount;
        private System.Windows.Forms.NumericUpDown numDiscount;
        private System.Windows.Forms.Label lblPreview;
        private System.Windows.Forms.CheckBox chkPos;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnSave;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            lblName = new Label();
            txtName = new TextBox();
            lblCategory = new Label();
            cboCategory = new ComboBox();
            chkOnline = new CheckBox();
            lblBasePrice = new Label();
            numBasePrice = new NumericUpDown();
            lblDiscount = new Label();
            numDiscount = new NumericUpDown();
            lblPreview = new Label();
            chkPos = new CheckBox();
            btnCancel = new Button();
            btnSave = new Button();
            ((System.ComponentModel.ISupportInitialize)numBasePrice).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numDiscount).BeginInit();
            SuspendLayout();
            // 
            // lblName
            // 
            lblName.AutoSize = true;
            lblName.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblName.ForeColor = UiTheme.TextMain;
            lblName.Location = new Point(24, 24);
            lblName.Name = "lblName";
            lblName.Text = "Tên món";
            // 
            // txtName
            // 
            txtName.Location = new Point(24, 46);
            txtName.MaxLength = 160;
            txtName.Name = "txtName";
            txtName.Size = new Size(390, 29);
            txtName.TabIndex = 0;
            // 
            // lblCategory
            // 
            lblCategory.AutoSize = true;
            lblCategory.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblCategory.ForeColor = UiTheme.TextMain;
            lblCategory.Location = new Point(24, 86);
            lblCategory.Name = "lblCategory";
            lblCategory.Text = "Phân loại";
            // 
            // cboCategory
            // 
            cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCategory.Location = new Point(24, 108);
            cboCategory.Name = "cboCategory";
            cboCategory.Size = new Size(390, 29);
            cboCategory.TabIndex = 1;
            // 
            // chkOnline
            // 
            chkOnline.AutoSize = true;
            chkOnline.ForeColor = UiTheme.TextMain;
            chkOnline.Location = new Point(200, 309);
            chkOnline.Name = "chkOnline";
            chkOnline.TabIndex = 5;
            chkOnline.Text = "Bán trên web";
            // 
            // lblBasePrice
            // 
            lblBasePrice.AutoSize = true;
            lblBasePrice.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblBasePrice.ForeColor = UiTheme.TextMain;
            lblBasePrice.Location = new Point(24, 148);
            lblBasePrice.Name = "lblBasePrice";
            lblBasePrice.Size = new Size(124, 23);
            lblBasePrice.TabIndex = 11;
            lblBasePrice.Text = "Giá gốc (VNĐ)";
            // 
            // numBasePrice
            // 
            numBasePrice.Location = new Point(24, 170);
            numBasePrice.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            numBasePrice.Name = "numBasePrice";
            numBasePrice.Size = new Size(390, 29);
            numBasePrice.TabIndex = 2;
            numBasePrice.ThousandsSeparator = true;
            numBasePrice.Value = new decimal(new int[] { 89000, 0, 0, 0 });
            // 
            // lblDiscount
            // 
            lblDiscount.AutoSize = true;
            lblDiscount.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblDiscount.ForeColor = UiTheme.TextMain;
            lblDiscount.Location = new Point(24, 210);
            lblDiscount.Name = "lblDiscount";
            lblDiscount.Size = new Size(248, 23);
            lblDiscount.TabIndex = 10;
            lblDiscount.Text = "Giảm giá / Khuyến mãi (VNĐ)";
            // 
            // numDiscount
            // 
            numDiscount.Location = new Point(24, 232);
            numDiscount.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            numDiscount.Name = "numDiscount";
            numDiscount.Size = new Size(390, 29);
            numDiscount.TabIndex = 3;
            numDiscount.ThousandsSeparator = true;
            numDiscount.Value = new decimal(new int[] { 10000, 0, 0, 0 });
            // 
            // lblPreview
            // 
            lblPreview.AutoSize = true;
            lblPreview.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblPreview.ForeColor = UiTheme.Primary;
            lblPreview.Location = new Point(24, 274);
            lblPreview.Name = "lblPreview";
            lblPreview.Size = new Size(301, 25);
            lblPreview.TabIndex = 9;
            lblPreview.Text = "Giá bán: 79.000 đ";
            // 
            // chkPos
            // 
            chkPos.AutoSize = true;
            chkPos.Checked = true;
            chkPos.CheckState = CheckState.Checked;
            chkPos.ForeColor = UiTheme.TextMain;
            chkPos.Location = new Point(24, 309);
            chkPos.Name = "chkPos";
            chkPos.Size = new Size(141, 25);
            chkPos.TabIndex = 4;
            chkPos.Text = "Bán tại quầy";
            // 
            // btnCancel
            // 
            btnCancel.BackColor = UiTheme.CardBg;
            btnCancel.FlatAppearance.BorderColor = UiTheme.Border;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnCancel.ForeColor = UiTheme.TextMuted;
            btnCancel.Location = new Point(228, 364);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(90, 36);
            btnCancel.TabIndex = 6;
            btnCancel.Text = "Hủy Bỏ";
            btnCancel.UseVisualStyleBackColor = false;
            // 
            // btnSave
            // 
            btnSave.BackColor = UiTheme.Primary;
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnSave.ForeColor = UiTheme.CardBg;
            btnSave.Location = new Point(324, 364);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(90, 36);
            btnSave.TabIndex = 7;
            btnSave.Text = "Lưu";
            btnSave.UseVisualStyleBackColor = false;
            // 
            // EditFnBPriceModal
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = UiTheme.CardBg;
            ClientSize = new Size(444, 425);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);
            Controls.Add(chkPos);
            Controls.Add(chkOnline);
            Controls.Add(cboCategory);
            Controls.Add(lblCategory);
            Controls.Add(txtName);
            Controls.Add(lblName);
            Controls.Add(lblPreview);
            Controls.Add(numDiscount);
            Controls.Add(lblDiscount);
            Controls.Add(numBasePrice);
            Controls.Add(lblBasePrice);
            Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "EditFnBPriceModal";
            StartPosition = FormStartPosition.CenterParent;
            Text = "S\u1EEDa m\u00F3n";
            ((System.ComponentModel.ISupportInitialize)numBasePrice).EndInit();
            ((System.ComponentModel.ISupportInitialize)numDiscount).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
