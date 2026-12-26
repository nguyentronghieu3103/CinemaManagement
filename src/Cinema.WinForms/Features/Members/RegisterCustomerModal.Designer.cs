using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members
{
    partial class RegisterCustomerModal
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblPhone;
        private System.Windows.Forms.TextBox txtPhone;
        private System.Windows.Forms.Label lblEmail;
        private System.Windows.Forms.TextBox txtEmail;
        private System.Windows.Forms.Label lblBirthDate;
        private System.Windows.Forms.DateTimePicker dtpBirthDate;
        private System.Windows.Forms.Label lblGender;
        private System.Windows.Forms.ComboBox cmbGender;
        private System.Windows.Forms.CheckBox chkConsent;
        private System.Windows.Forms.Button btnSave;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.lblPhone = new System.Windows.Forms.Label();
            this.txtPhone = new System.Windows.Forms.TextBox();
            this.lblEmail = new System.Windows.Forms.Label();
            this.txtEmail = new System.Windows.Forms.TextBox();
            this.lblBirthDate = new System.Windows.Forms.Label();
            this.dtpBirthDate = new System.Windows.Forms.DateTimePicker();
            this.lblGender = new System.Windows.Forms.Label();
            this.cmbGender = new System.Windows.Forms.ComboBox();
            this.chkConsent = new System.Windows.Forms.CheckBox();
            this.btnSave = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // RegisterCustomerModal
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = UiTheme.CardBg;
            this.ClientSize = new System.Drawing.Size(434, 441);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.chkConsent);
            this.Controls.Add(this.cmbGender);
            this.Controls.Add(this.lblGender);
            this.Controls.Add(this.dtpBirthDate);
            this.Controls.Add(this.lblBirthDate);
            this.Controls.Add(this.txtEmail);
            this.Controls.Add(this.lblEmail);
            this.Controls.Add(this.txtPhone);
            this.Controls.Add(this.lblPhone);
            this.Controls.Add(this.txtName);
            this.Controls.Add(this.lblName);
            this.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "RegisterCustomerModal";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "\u0110\u0103ng k\u00FD th\u00E0nh vi\u00EAn";
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblName.ForeColor = UiTheme.TextMain;
            this.lblName.Location = new System.Drawing.Point(24, 20);
            this.lblName.Name = "lblName";
            this.lblName.Text = "H\u1ECD t\u00EAn";
            // 
            // txtName
            // 
            this.txtName.Location = new System.Drawing.Point(24, 42);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(380, 25);
            this.txtName.TabIndex = 0;
            // 
            // lblPhone
            // 
            this.lblPhone.AutoSize = true;
            this.lblPhone.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblPhone.ForeColor = UiTheme.TextMain;
            this.lblPhone.Location = new System.Drawing.Point(24, 80);
            this.lblPhone.Name = "lblPhone";
            this.lblPhone.Text = "S\u1ED1 \u0111i\u1EC7n tho\u1EA1i";
            // 
            // txtPhone
            // 
            this.txtPhone.Location = new System.Drawing.Point(24, 102);
            this.txtPhone.Name = "txtPhone";
            this.txtPhone.Size = new System.Drawing.Size(380, 25);
            this.txtPhone.TabIndex = 1;
            // 
            // lblEmail
            // 
            this.lblEmail.AutoSize = true;
            this.lblEmail.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblEmail.ForeColor = UiTheme.TextMain;
            this.lblEmail.Location = new System.Drawing.Point(24, 140);
            this.lblEmail.Name = "lblEmail";
            this.lblEmail.Text = "Email";
            // 
            // txtEmail
            // 
            this.txtEmail.Location = new System.Drawing.Point(24, 162);
            this.txtEmail.Name = "txtEmail";
            this.txtEmail.Size = new System.Drawing.Size(380, 25);
            this.txtEmail.TabIndex = 2;
            // 
            // lblBirthDate
            // 
            this.lblBirthDate.AutoSize = true;
            this.lblBirthDate.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblBirthDate.ForeColor = UiTheme.TextMain;
            this.lblBirthDate.Location = new System.Drawing.Point(24, 200);
            this.lblBirthDate.Name = "lblBirthDate";
            this.lblBirthDate.Text = "Ng\u00E0y sinh (t\u00F9y ch\u1ECDn)";
            // 
            // dtpBirthDate
            // 
            this.dtpBirthDate.AccessibleName = "Ng\u00E0y sinh, t\u00F9y ch\u1ECDn";
            this.dtpBirthDate.CustomFormat = "'dd/mm/yyyy'";
            this.dtpBirthDate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpBirthDate.Location = new System.Drawing.Point(24, 222);
            this.dtpBirthDate.Name = "dtpBirthDate";
            this.dtpBirthDate.ShowCheckBox = true;
            this.dtpBirthDate.Checked = false;
            this.dtpBirthDate.Size = new System.Drawing.Size(380, 25);
            this.dtpBirthDate.TabIndex = 3;
            // 
            // lblGender
            // 
            this.lblGender.AutoSize = true;
            this.lblGender.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblGender.ForeColor = UiTheme.TextMain;
            this.lblGender.Location = new System.Drawing.Point(24, 260);
            this.lblGender.Name = "lblGender";
            this.lblGender.Text = "Gi\u1EDBi t\u00EDnh (t\u00F9y ch\u1ECDn)";
            // 
            // cmbGender
            // 
            this.cmbGender.AccessibleName = "Gi\u1EDBi t\u00EDnh, t\u00F9y ch\u1ECDn";
            this.cmbGender.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbGender.FormattingEnabled = true;
            this.cmbGender.Items.AddRange(new object[] { "Ch\u01B0a ch\u1ECDn", "Nam", "N\u1EEF", "Kh\u00E1c" });
            this.cmbGender.Location = new System.Drawing.Point(24, 282);
            this.cmbGender.Name = "cmbGender";
            this.cmbGender.Size = new System.Drawing.Size(380, 25);
            this.cmbGender.TabIndex = 4;
            // 
            // chkConsent
            // 
            this.chkConsent.AutoSize = true;
            this.chkConsent.Location = new System.Drawing.Point(24, 320);
            this.chkConsent.Name = "chkConsent";
            this.chkConsent.TabIndex = 5;
            this.chkConsent.Text = "Kh\u00E1ch h\u00E0ng \u0111\u1ED3ng \u00FD v\u1EDBi \u0111i\u1EC1u kho\u1EA3n th\u00E0nh vi\u00EAn";
            this.chkConsent.UseVisualStyleBackColor = true;
            // 
            // btnSave
            // 
            this.btnSave.BackColor = UiTheme.Primary;
            this.btnSave.FlatAppearance.BorderSize = 0;
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnSave.ForeColor = UiTheme.CardBg;
            this.btnSave.Location = new System.Drawing.Point(274, 350);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(130, 36);
            this.btnSave.TabIndex = 6;
            this.btnSave.Text = "L\u01B0u h\u1ED3 s\u01A1";
            this.btnSave.UseVisualStyleBackColor = false;
            // 
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
