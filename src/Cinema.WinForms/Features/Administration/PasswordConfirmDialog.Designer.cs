namespace Cinema.WinForms.Features.Administration;

partial class PasswordConfirmDialog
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
        message = new Label();
        passwordHost = new Panel();
        cancel = new Button();
        confirm = new Button();
        password = new TextBox();
        showPassword = new CheckBox();
        passwordHost.SuspendLayout();
        SuspendLayout();
        // 
        // message
        // 
        message.ForeColor = Color.FromArgb(15, 23, 42);
        message.Location = new Point(22, 18);
        message.Name = "message";
        message.Size = new Size(386, 58);
        message.TabIndex = 0;
        message.Text = "Tên thao tác.\nNhập lại mật khẩu của bạn để xác nhận.";
        message.UseMnemonic = false;
        // 
        // password
        // 
        password.Dock = DockStyle.Fill;
        password.Location = new Point(0, 0);
        password.Name = "password";
        password.PasswordChar = '●';
        password.PlaceholderText = "Mật khẩu hiện tại";
        password.Size = new Size(350, 29);
        password.TabIndex = 0;
        password.UseSystemPasswordChar = true;
        // 
        // showPassword
        // 
        showPassword.Appearance = Appearance.Button;
        showPassword.BackColor = Color.White;
        showPassword.Cursor = Cursors.Hand;
        showPassword.Dock = DockStyle.Right;
        showPassword.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        showPassword.FlatAppearance.CheckedBackColor = Color.FromArgb(219, 234, 254);
        showPassword.FlatStyle = FlatStyle.Flat;
        showPassword.Location = new Point(350, 0);
        showPassword.Name = "showPassword";
        showPassword.Size = new Size(36, 29);
        showPassword.TabIndex = 1;
        showPassword.TabStop = false;
        showPassword.Text = "👁";
        showPassword.TextAlign = ContentAlignment.MiddleCenter;
        showPassword.UseVisualStyleBackColor = false;
        // 
        // passwordHost
        // 
        passwordHost.BackColor = Color.Transparent;
        passwordHost.Controls.Add(password);
        passwordHost.Controls.Add(showPassword);
        passwordHost.Location = new Point(22, 84);
        passwordHost.Name = "passwordHost";
        passwordHost.Size = new Size(386, 29);
        passwordHost.TabIndex = 1;
        // 
        // cancel
        // 
        cancel.BackColor = Color.White;
        cancel.Cursor = Cursors.Hand;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        cancel.FlatStyle = FlatStyle.Flat;
        cancel.Font = new Font("Segoe UI", 9F);
        cancel.ForeColor = Color.FromArgb(15, 23, 42);
        cancel.Location = new Point(222, 134);
        cancel.Name = "cancel";
        cancel.Size = new Size(90, 36);
        cancel.TabIndex = 2;
        cancel.Text = "Hủy";
        cancel.UseVisualStyleBackColor = false;
        // 
        // confirm
        // 
        confirm.BackColor = Color.White;
        confirm.Cursor = Cursors.Hand;
        confirm.DialogResult = DialogResult.OK;
        confirm.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        confirm.FlatStyle = FlatStyle.Flat;
        confirm.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        confirm.ForeColor = Color.FromArgb(220, 38, 38);
        confirm.Location = new Point(318, 134);
        confirm.Name = "confirm";
        confirm.Size = new Size(90, 36);
        confirm.TabIndex = 3;
        confirm.Text = "Xác nhận";
        confirm.UseVisualStyleBackColor = false;
        // 
        // PasswordConfirmDialog
        // 
        AcceptButton = confirm;
        BackColor = Color.White;
        CancelButton = cancel;
        ClientSize = new Size(430, 190);
        Controls.Add(message);
        Controls.Add(passwordHost);
        Controls.Add(cancel);
        Controls.Add(confirm);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "PasswordConfirmDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Xác nhận thao tác nhạy cảm";
        passwordHost.ResumeLayout(false);
        passwordHost.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label message;
    private Panel passwordHost;
    private Button cancel;
    private Button confirm;
    private TextBox password;
    private CheckBox showPassword;
}
