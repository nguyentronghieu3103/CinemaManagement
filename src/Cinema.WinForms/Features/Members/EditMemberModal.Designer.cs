namespace Cinema.WinForms.Features.Members;

partial class EditMemberModal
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
        lblName = new Label();
        name = new TextBox();
        lblBirth = new Label();
        birth = new DateTimePicker();
        lblGender = new Label();
        gender = new ComboBox();
        lblPhone = new Label();
        phone = new TextBox();
        lblEmail = new Label();
        email = new TextBox();
        lblReason = new Label();
        reason = new TextBox();
        note = new Label();
        save = new Button();
        back = new Button();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.Location = new Point(20, 14);
        lblName.Name = "lblName";
        lblName.Size = new Size(380, 20);
        lblName.TabIndex = 0;
        lblName.Text = "Họ tên";
        // 
        // name
        // 
        name.Location = new Point(20, 36);
        name.MaxLength = 120;
        name.Name = "name";
        name.Size = new Size(380, 29);
        name.TabIndex = 1;
        // 
        // lblBirth
        // 
        lblBirth.Location = new Point(20, 74);
        lblBirth.Name = "lblBirth";
        lblBirth.Size = new Size(380, 20);
        lblBirth.TabIndex = 2;
        lblBirth.Text = "Ngày sinh";
        // 
        // birth
        // 
        birth.Checked = false;
        birth.CustomFormat = "dd/MM/yyyy";
        birth.Format = DateTimePickerFormat.Custom;
        birth.Location = new Point(20, 96);
        birth.Name = "birth";
        birth.ShowCheckBox = true;
        birth.Size = new Size(380, 29);
        birth.TabIndex = 3;
        // 
        // lblGender
        // 
        lblGender.Location = new Point(20, 134);
        lblGender.Name = "lblGender";
        lblGender.Size = new Size(380, 20);
        lblGender.TabIndex = 4;
        lblGender.Text = "Giới tính";
        // 
        // gender
        // 
        gender.DropDownStyle = ComboBoxStyle.DropDownList;
        gender.Items.AddRange(new object[] { "Chưa chọn", "Nam", "Nữ", "Khác" });
        gender.Location = new Point(20, 156);
        gender.Name = "gender";
        gender.Size = new Size(380, 29);
        gender.TabIndex = 5;
        // 
        // lblPhone
        // 
        lblPhone.Location = new Point(20, 194);
        lblPhone.Name = "lblPhone";
        lblPhone.Size = new Size(380, 20);
        lblPhone.TabIndex = 6;
        lblPhone.Text = "Số điện thoại";
        // 
        // phone
        // 
        phone.Location = new Point(20, 216);
        phone.MaxLength = 10;
        phone.Name = "phone";
        phone.Size = new Size(380, 29);
        phone.TabIndex = 7;
        // 
        // lblEmail
        // 
        lblEmail.Location = new Point(20, 254);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(380, 20);
        lblEmail.TabIndex = 8;
        lblEmail.Text = "Email";
        // 
        // email
        // 
        email.Location = new Point(20, 276);
        email.MaxLength = 254;
        email.Name = "email";
        email.Size = new Size(380, 29);
        email.TabIndex = 9;
        // 
        // lblReason
        // 
        lblReason.Location = new Point(20, 314);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(380, 20);
        lblReason.TabIndex = 10;
        lblReason.Text = "Lý do";
        // 
        // reason
        // 
        reason.Location = new Point(20, 336);
        reason.MaxLength = 400;
        reason.Name = "reason";
        reason.PlaceholderText = "Bắt buộc khi đổi số điện thoại hoặc email";
        reason.Size = new Size(380, 29);
        reason.TabIndex = 11;
        // 
        // note
        // 
        note.ForeColor = Color.FromArgb(100, 116, 139);
        note.Location = new Point(20, 374);
        note.Name = "note";
        note.Size = new Size(380, 48);
        note.TabIndex = 12;
        note.Text = "Khách chưa có tài khoản web. Đổi số điện thoại hoặc email thì phải ghi lý do.";
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(37, 99, 235);
        save.Cursor = Cursors.Hand;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(190, 434);
        save.Name = "save";
        save.Size = new Size(90, 36);
        save.TabIndex = 13;
        save.Text = "Lưu";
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
        back.Location = new Point(290, 434);
        back.Name = "back";
        back.Size = new Size(110, 36);
        back.TabIndex = 14;
        back.Text = "Hủy thao tác";
        back.UseVisualStyleBackColor = false;
        // 
        // EditMemberModal
        // 
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        CancelButton = back;
        ClientSize = new Size(420, 484);
        Controls.Add(lblName);
        Controls.Add(name);
        Controls.Add(lblBirth);
        Controls.Add(birth);
        Controls.Add(lblGender);
        Controls.Add(gender);
        Controls.Add(lblPhone);
        Controls.Add(phone);
        Controls.Add(lblEmail);
        Controls.Add(email);
        Controls.Add(lblReason);
        Controls.Add(reason);
        Controls.Add(note);
        Controls.Add(save);
        Controls.Add(back);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "EditMemberModal";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Sửa hồ sơ - TV001";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox name;
    private Label lblBirth;
    private DateTimePicker birth;
    private Label lblGender;
    private ComboBox gender;
    private Label lblPhone;
    private TextBox phone;
    private Label lblEmail;
    private TextBox email;
    private Label lblReason;
    private TextBox reason;
    private Label note;
    private Button save;
    private Button back;
}
