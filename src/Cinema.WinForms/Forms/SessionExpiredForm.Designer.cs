namespace Cinema.WinForms.Forms;

partial class SessionExpiredForm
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
        note = new Label();
        owner = new Label();
        account = new TextBox();
        password = new TextBox();
        error = new Label();
        login = new Button();
        logout = new Button();
        SuspendLayout();
        // 
        // note
        // 
        note.Location = new Point(20, 16);
        note.Name = "note";
        note.Size = new Size(380, 104);
        note.TabIndex = 0;
        note.Text = "Phiên đăng nhập đã hết vì lâu không thao tác, hoặc tài khoản vừa được thay đổi. Nhập mật khẩu để làm tiếp, dữ liệu đang nhập dở vẫn còn. Nếu Quản lý vừa đổi tên đăng nhập, hãy nhập tên mới.";
        // 
        // owner
        // 
        owner.AutoEllipsis = true;
        owner.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        owner.Location = new Point(20, 124);
        owner.Name = "owner";
        owner.Size = new Size(380, 24);
        owner.TabIndex = 1;
        owner.Text = "Tài khoản của Nhân viên";
        owner.UseMnemonic = false;
        // 
        // account
        // 
        account.Location = new Point(20, 154);
        account.MaxLength = 100;
        account.Name = "account";
        account.PlaceholderText = "Tên đăng nhập";
        account.Size = new Size(380, 29);
        account.TabIndex = 2;
        // 
        // password
        // 
        password.Location = new Point(20, 190);
        password.MaxLength = 128;
        password.Name = "password";
        password.PasswordChar = '●';
        password.PlaceholderText = "Mật khẩu";
        password.Size = new Size(380, 29);
        password.TabIndex = 3;
        password.UseSystemPasswordChar = true;
        // 
        // error
        // 
        error.ForeColor = Color.FromArgb(220, 38, 38);
        error.Location = new Point(20, 224);
        error.Name = "error";
        error.Size = new Size(380, 40);
        error.TabIndex = 4;
        // 
        // login
        // 
        login.BackColor = Color.FromArgb(37, 99, 235);
        login.Cursor = Cursors.Hand;
        login.FlatAppearance.BorderSize = 0;
        login.FlatStyle = FlatStyle.Flat;
        login.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        login.ForeColor = Color.White;
        login.Location = new Point(170, 272);
        login.Name = "login";
        login.Size = new Size(110, 36);
        login.TabIndex = 5;
        login.Text = "Đăng nhập";
        login.UseVisualStyleBackColor = false;
        // 
        // logout
        // 
        logout.BackColor = Color.White;
        logout.Cursor = Cursors.Hand;
        logout.DialogResult = DialogResult.Cancel;
        logout.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        logout.FlatStyle = FlatStyle.Flat;
        logout.Font = new Font("Segoe UI", 9F);
        logout.ForeColor = Color.FromArgb(15, 23, 42);
        logout.Location = new Point(290, 272);
        logout.Name = "logout";
        logout.Size = new Size(110, 36);
        logout.TabIndex = 6;
        logout.Text = "Đăng xuất";
        logout.UseVisualStyleBackColor = false;
        // 
        // SessionExpiredForm
        // 
        AcceptButton = login;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        ClientSize = new Size(420, 326);
        Controls.Add(note);
        Controls.Add(owner);
        Controls.Add(account);
        Controls.Add(password);
        Controls.Add(error);
        Controls.Add(login);
        Controls.Add(logout);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        Name = "SessionExpiredForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Phiên đăng nhập đã hết";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label note;
    private Label owner;
    private TextBox account;
    private TextBox password;
    private Label error;
    private Button login;
    private Button logout;
}
