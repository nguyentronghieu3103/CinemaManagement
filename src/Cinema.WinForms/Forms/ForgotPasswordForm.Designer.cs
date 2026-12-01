namespace Cinema.WinForms.Forms;

partial class ForgotPasswordForm
{
    private Label heading;
    private Label description;
    private Label emailInputLabel;
    private TextBox emailInput;
    private Label message;
    private Button sendButton;
    private Button closeButton;

    private void InitializeComponent()
    {
        heading = new Label();
        description = new Label();
        emailInputLabel = new Label();
        emailInput = new TextBox();
        message = new Label();
        sendButton = new Button();
        closeButton = new Button();
        SuspendLayout();

        heading.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
        heading.Location = new Point(28, 24);
        heading.Name = "heading";
        heading.Size = new Size(404, 38);
        heading.Text = "Quên mật khẩu";

        description.ForeColor = Color.FromArgb(100, 116, 139);
        description.Location = new Point(28, 70);
        description.Name = "description";
        description.Size = new Size(404, 40);
        description.Text = "Nhập email đã đăng ký để nhận mã OTP.";

        emailInputLabel.Location = new Point(28, 113);
        emailInputLabel.Name = "emailInputLabel";
        emailInputLabel.Size = new Size(404, 22);
        emailInputLabel.Text = "Email đã đăng ký";

        emailInput.AccessibleName = "Email đã đăng ký";
        emailInput.Location = new Point(28, 138);
        emailInput.MaxLength = 254;
        emailInput.Name = "emailInput";
        emailInput.Size = new Size(404, 25);
        emailInput.TabIndex = 0;
        emailInput.PlaceholderText = "tenban@gmail.com";

        message.Location = new Point(28, 177);
        message.Name = "message";
        message.Size = new Size(404, 44);

        sendButton.BackColor = Color.FromArgb(37, 99, 235);
        sendButton.FlatAppearance.BorderSize = 0;
        sendButton.FlatStyle = FlatStyle.Flat;
        sendButton.ForeColor = Color.White;
        sendButton.Location = new Point(302, 226);
        sendButton.Name = "sendButton";
        sendButton.Size = new Size(130, 38);
        sendButton.TabIndex = 1;
        sendButton.Text = "Gửi OTP";
        sendButton.UseVisualStyleBackColor = false;

        closeButton.DialogResult = DialogResult.Cancel;
        closeButton.Location = new Point(214, 226);
        closeButton.Name = "closeButton";
        closeButton.Size = new Size(80, 38);
        closeButton.TabIndex = 2;
        closeButton.Text = "Đóng";
        closeButton.UseVisualStyleBackColor = true;

        AcceptButton = sendButton;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        CancelButton = closeButton;
        ClientSize = new Size(460, 290);
        Controls.Add(heading);
        Controls.Add(description);
        Controls.Add(emailInputLabel);
        Controls.Add(emailInput);
        Controls.Add(message);
        Controls.Add(sendButton);
        Controls.Add(closeButton);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(15, 23, 42);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ForgotPasswordForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Quên mật khẩu - STORYLINE";
        ResumeLayout(false);
        PerformLayout();
    }
}
