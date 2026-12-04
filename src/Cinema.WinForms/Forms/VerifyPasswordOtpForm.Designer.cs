namespace Cinema.WinForms.Forms;

partial class VerifyPasswordOtpForm
{
    private Label heading;
    private Label otpInputLabel;
    private TextBox otpInput;
    private Label message;
    private Button verifyButton;
    private Button backButton;
    private Button resendButton;

    private void InitializeComponent()
    {
        heading = new Label();
        otpInputLabel = new Label();
        otpInput = new TextBox();
        message = new Label();
        verifyButton = new Button();
        backButton = new Button();
        resendButton = new Button();
        SuspendLayout();
        // 
        // heading
        // 
        heading.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
        heading.Location = new Point(28, 24);
        heading.Name = "heading";
        heading.Size = new Size(404, 38);
        heading.TabIndex = 0;
        heading.Text = "Nhập mã OTP";
        // 
        // otpInputLabel
        // 
        otpInputLabel.Location = new Point(28, 91);
        otpInputLabel.Name = "otpInputLabel";
        otpInputLabel.Size = new Size(404, 22);
        otpInputLabel.TabIndex = 2;
        otpInputLabel.Text = "Mã OTP";
        otpInputLabel.Click += otpInputLabel_Click;
        // 
        // otpInput
        // 
        otpInput.AccessibleName = "Mã OTP";
        otpInput.Location = new Point(28, 130);
        otpInput.MaxLength = 6;
        otpInput.Name = "otpInput";
        otpInput.PlaceholderText = "Mã 6 chữ số";
        otpInput.Size = new Size(404, 30);
        otpInput.TabIndex = 0;
        // 
        // message
        // 
        message.Location = new Point(28, 183);
        message.Name = "message";
        message.Size = new Size(404, 44);
        message.TabIndex = 3;
        // 
        // verifyButton
        // 
        verifyButton.BackColor = Color.FromArgb(37, 99, 235);
        verifyButton.FlatAppearance.BorderSize = 0;
        verifyButton.FlatStyle = FlatStyle.Flat;
        verifyButton.ForeColor = Color.White;
        verifyButton.Location = new Point(302, 238);
        verifyButton.Name = "verifyButton";
        verifyButton.Size = new Size(130, 38);
        verifyButton.TabIndex = 1;
        verifyButton.Text = "Xác nhận mã";
        verifyButton.UseVisualStyleBackColor = false;
        // 
        // backButton
        // 
        backButton.DialogResult = DialogResult.Retry;
        backButton.Location = new Point(214, 238);
        backButton.Name = "backButton";
        backButton.Size = new Size(80, 38);
        backButton.TabIndex = 2;
        backButton.Text = "Quay lại";
        backButton.UseVisualStyleBackColor = true;
        // 
        // resendButton
        // 
        resendButton.Location = new Point(110, 238);
        resendButton.Name = "resendButton";
        resendButton.Size = new Size(96, 38);
        resendButton.TabIndex = 3;
        resendButton.Text = "Gửi lại mã";
        resendButton.UseVisualStyleBackColor = true;
        // 
        // VerifyPasswordOtpForm
        // 
        AcceptButton = verifyButton;
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        CancelButton = backButton;
        ClientSize = new Size(460, 304);
        Controls.Add(heading);
        Controls.Add(otpInputLabel);
        Controls.Add(otpInput);
        Controls.Add(message);
        Controls.Add(verifyButton);
        Controls.Add(backButton);
        Controls.Add(resendButton);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(15, 23, 42);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "VerifyPasswordOtpForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Nhập mã OTP - STORYLINE";
        ResumeLayout(false);
        PerformLayout();
    }
}
