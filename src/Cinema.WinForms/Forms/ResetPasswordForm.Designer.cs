namespace Cinema.WinForms.Forms;

partial class ResetPasswordForm
{
    private Label heading;
    private Label passwordInputLabel;
    private TextBox passwordInput;
    private Label confirmationInputLabel;
    private TextBox confirmationInput;
    private Label message;
    private Button saveButton;
    private Button backButton;

    private void InitializeComponent()
    {
        heading = new Label();
        passwordInputLabel = new Label();
        passwordInput = new TextBox();
        confirmationInputLabel = new Label();
        confirmationInput = new TextBox();
        message = new Label();
        saveButton = new Button();
        backButton = new Button();
        SuspendLayout();
        // 
        // heading
        // 
        heading.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
        heading.Location = new Point(28, 24);
        heading.Name = "heading";
        heading.Size = new Size(404, 38);
        heading.TabIndex = 0;
        heading.Text = "Đặt mật khẩu mới";
        // 
        // passwordInputLabel
        // 
        passwordInputLabel.Location = new Point(28, 109);
        passwordInputLabel.Name = "passwordInputLabel";
        passwordInputLabel.Size = new Size(404, 22);
        passwordInputLabel.TabIndex = 2;
        passwordInputLabel.Text = "Mật khẩu mới";
        // 
        // passwordInput
        // 
        passwordInput.AccessibleName = "Mật khẩu mới";
        passwordInput.Location = new Point(28, 134);
        passwordInput.MaxLength = 128;
        passwordInput.Name = "passwordInput";
        passwordInput.Size = new Size(404, 30);
        passwordInput.TabIndex = 0;
        passwordInput.UseSystemPasswordChar = true;
        // 
        // confirmationInputLabel
        // 
        confirmationInputLabel.Location = new Point(28, 176);
        confirmationInputLabel.Name = "confirmationInputLabel";
        confirmationInputLabel.Size = new Size(404, 22);
        confirmationInputLabel.TabIndex = 3;
        confirmationInputLabel.Text = "Xác nhận mật khẩu";
        // 
        // confirmationInput
        // 
        confirmationInput.AccessibleName = "Xác nhận mật khẩu";
        confirmationInput.Location = new Point(28, 201);
        confirmationInput.MaxLength = 128;
        confirmationInput.Name = "confirmationInput";
        confirmationInput.Size = new Size(404, 30);
        confirmationInput.TabIndex = 1;
        confirmationInput.UseSystemPasswordChar = true;
        // 
        // message
        // 
        message.Location = new Point(28, 243);
        message.Name = "message";
        message.Size = new Size(404, 44);
        message.TabIndex = 4;
        // 
        // saveButton
        // 
        saveButton.BackColor = Color.FromArgb(37, 99, 235);
        saveButton.FlatAppearance.BorderSize = 0;
        saveButton.FlatStyle = FlatStyle.Flat;
        saveButton.ForeColor = Color.White;
        saveButton.Location = new Point(270, 304);
        saveButton.Name = "saveButton";
        saveButton.Size = new Size(162, 38);
        saveButton.TabIndex = 2;
        saveButton.Text = "Đặt lại mật khẩu";
        saveButton.UseVisualStyleBackColor = false;
        // 
        // backButton
        // 
        backButton.DialogResult = DialogResult.Retry;
        backButton.Location = new Point(182, 304);
        backButton.Name = "backButton";
        backButton.Size = new Size(80, 38);
        backButton.TabIndex = 3;
        backButton.Text = "Quay lại";
        backButton.UseVisualStyleBackColor = true;
        // 
        // ResetPasswordForm
        // 
        AcceptButton = saveButton;
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        CancelButton = backButton;
        ClientSize = new Size(460, 366);
        Controls.Add(heading);
        Controls.Add(passwordInputLabel);
        Controls.Add(passwordInput);
        Controls.Add(confirmationInputLabel);
        Controls.Add(confirmationInput);
        Controls.Add(message);
        Controls.Add(saveButton);
        Controls.Add(backButton);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(15, 23, 42);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ResetPasswordForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Đặt mật khẩu mới - STORYLINE";
        ResumeLayout(false);
        PerformLayout();
    }
}
