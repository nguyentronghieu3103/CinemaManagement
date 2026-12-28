namespace Cinema.WinForms.Features.Administration;

partial class AdminPasswordResetDialog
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
        fields = new TableLayoutPanel();
        buttons = new FlowLayoutPanel();
        lblAccount = new Label();
        lblCurrent = new Label();
        currentHost = new Panel();
        errCurrent = new Label();
        lblNewPassword = new Label();
        newPasswordHost = new Panel();
        errNew = new Label();
        lblConfirm = new Label();
        confirmHost = new Panel();
        errConfirm = new Label();
        ruleLength = new Label();
        ruleUpper = new Label();
        ruleLower = new Label();
        ruleDigit = new Label();
        ruleMatch = new Label();
        mustChange = new CheckBox();
        current = new TextBox();
        showCurrent = new CheckBox();
        newPassword = new TextBox();
        showNewPassword = new CheckBox();
        confirm = new TextBox();
        showConfirm = new CheckBox();
        ok = new Button();
        cancel = new Button();
        fields.SuspendLayout();
        currentHost.SuspendLayout();
        newPasswordHost.SuspendLayout();
        confirmHost.SuspendLayout();
        buttons.SuspendLayout();
        SuspendLayout();
        // 
        // lblAccount
        // 
        lblAccount.AutoSize = true;
        lblAccount.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblAccount.Location = new Point(0, 0);
        lblAccount.Margin = new Padding(0, 0, 0, 6);
        lblAccount.Name = "lblAccount";
        lblAccount.Size = new Size(318, 23);
        lblAccount.TabIndex = 0;
        lblAccount.Text = "Đặt lại mật khẩu cho tài khoản \"Mẫu\".";
        lblAccount.UseMnemonic = false;
        // 
        // lblCurrent
        // 
        lblCurrent.AutoSize = true;
        lblCurrent.Font = new Font("Segoe UI", 8.5F);
        lblCurrent.ForeColor = Color.FromArgb(100, 116, 139);
        lblCurrent.Location = new Point(0, 37);
        lblCurrent.Margin = new Padding(0, 8, 0, 2);
        lblCurrent.Name = "lblCurrent";
        lblCurrent.Size = new Size(312, 20);
        lblCurrent.TabIndex = 1;
        lblCurrent.Text = "1. Mật khẩu của bạn (Admin đang đăng nhập)";
        lblCurrent.UseMnemonic = false;
        // 
        // current
        // 
        current.Dock = DockStyle.Fill;
        current.Location = new Point(0, 0);
        current.Name = "current";
        current.PasswordChar = '●';
        current.PlaceholderText = "Mật khẩu bạn dùng để đăng nhập tài khoản Admin";
        current.Size = new Size(380, 29);
        current.TabIndex = 0;
        current.UseSystemPasswordChar = true;
        // 
        // showCurrent
        // 
        showCurrent.Appearance = Appearance.Button;
        showCurrent.BackColor = Color.White;
        showCurrent.Cursor = Cursors.Hand;
        showCurrent.Dock = DockStyle.Right;
        showCurrent.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        showCurrent.FlatAppearance.CheckedBackColor = Color.FromArgb(219, 234, 254);
        showCurrent.FlatStyle = FlatStyle.Flat;
        showCurrent.Location = new Point(380, 0);
        showCurrent.Name = "showCurrent";
        showCurrent.Size = new Size(36, 29);
        showCurrent.TabIndex = 1;
        showCurrent.TabStop = false;
        showCurrent.Text = "👁";
        showCurrent.TextAlign = ContentAlignment.MiddleCenter;
        showCurrent.UseVisualStyleBackColor = false;
        // 
        // currentHost
        // 
        currentHost.BackColor = Color.Transparent;
        currentHost.Controls.Add(current);
        currentHost.Controls.Add(showCurrent);
        currentHost.Dock = DockStyle.Top;
        currentHost.Location = new Point(0, 59);
        currentHost.Margin = new Padding(0, 0, 0, 2);
        currentHost.Name = "currentHost";
        currentHost.Size = new Size(416, 29);
        currentHost.TabIndex = 2;
        // 
        // errCurrent
        // 
        errCurrent.AutoSize = true;
        errCurrent.Font = new Font("Segoe UI", 8.5F);
        errCurrent.ForeColor = Color.FromArgb(220, 38, 38);
        errCurrent.Location = new Point(0, 0);
        errCurrent.Margin = new Padding(0, 0, 0, 4);
        errCurrent.Name = "errCurrent";
        errCurrent.Size = new Size(100, 23);
        errCurrent.TabIndex = 3;
        errCurrent.UseMnemonic = false;
        errCurrent.Visible = false;
        // 
        // lblNewPassword
        // 
        lblNewPassword.AutoSize = true;
        lblNewPassword.Font = new Font("Segoe UI", 8.5F);
        lblNewPassword.ForeColor = Color.FromArgb(100, 116, 139);
        lblNewPassword.Location = new Point(0, 98);
        lblNewPassword.Margin = new Padding(0, 8, 0, 2);
        lblNewPassword.Name = "lblNewPassword";
        lblNewPassword.Size = new Size(115, 20);
        lblNewPassword.TabIndex = 4;
        lblNewPassword.Text = "2. Mật khẩu mới";
        lblNewPassword.UseMnemonic = false;
        // 
        // newPassword
        // 
        newPassword.Dock = DockStyle.Fill;
        newPassword.Location = new Point(0, 0);
        newPassword.Name = "newPassword";
        newPassword.PasswordChar = '●';
        newPassword.PlaceholderText = "Mật khẩu mới cho tài khoản này";
        newPassword.Size = new Size(380, 29);
        newPassword.TabIndex = 0;
        newPassword.UseSystemPasswordChar = true;
        // 
        // showNewPassword
        // 
        showNewPassword.Appearance = Appearance.Button;
        showNewPassword.BackColor = Color.White;
        showNewPassword.Cursor = Cursors.Hand;
        showNewPassword.Dock = DockStyle.Right;
        showNewPassword.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        showNewPassword.FlatAppearance.CheckedBackColor = Color.FromArgb(219, 234, 254);
        showNewPassword.FlatStyle = FlatStyle.Flat;
        showNewPassword.Location = new Point(380, 0);
        showNewPassword.Name = "showNewPassword";
        showNewPassword.Size = new Size(36, 29);
        showNewPassword.TabIndex = 1;
        showNewPassword.TabStop = false;
        showNewPassword.Text = "👁";
        showNewPassword.TextAlign = ContentAlignment.MiddleCenter;
        showNewPassword.UseVisualStyleBackColor = false;
        // 
        // newPasswordHost
        // 
        newPasswordHost.BackColor = Color.Transparent;
        newPasswordHost.Controls.Add(newPassword);
        newPasswordHost.Controls.Add(showNewPassword);
        newPasswordHost.Dock = DockStyle.Top;
        newPasswordHost.Location = new Point(0, 120);
        newPasswordHost.Margin = new Padding(0, 0, 0, 2);
        newPasswordHost.Name = "newPasswordHost";
        newPasswordHost.Size = new Size(416, 29);
        newPasswordHost.TabIndex = 5;
        // 
        // errNew
        // 
        errNew.AutoSize = true;
        errNew.Font = new Font("Segoe UI", 8.5F);
        errNew.ForeColor = Color.FromArgb(220, 38, 38);
        errNew.Location = new Point(0, 0);
        errNew.Margin = new Padding(0, 0, 0, 4);
        errNew.Name = "errNew";
        errNew.Size = new Size(100, 23);
        errNew.TabIndex = 6;
        errNew.UseMnemonic = false;
        errNew.Visible = false;
        // 
        // lblConfirm
        // 
        lblConfirm.AutoSize = true;
        lblConfirm.Font = new Font("Segoe UI", 8.5F);
        lblConfirm.ForeColor = Color.FromArgb(100, 116, 139);
        lblConfirm.Location = new Point(0, 159);
        lblConfirm.Margin = new Padding(0, 8, 0, 2);
        lblConfirm.Name = "lblConfirm";
        lblConfirm.Size = new Size(175, 20);
        lblConfirm.TabIndex = 7;
        lblConfirm.Text = "3. Nhập lại mật khẩu mới";
        lblConfirm.UseMnemonic = false;
        // 
        // confirm
        // 
        confirm.Dock = DockStyle.Fill;
        confirm.Location = new Point(0, 0);
        confirm.Name = "confirm";
        confirm.PasswordChar = '●';
        confirm.PlaceholderText = "Nhập lại mật khẩu mới";
        confirm.Size = new Size(380, 29);
        confirm.TabIndex = 0;
        confirm.UseSystemPasswordChar = true;
        // 
        // showConfirm
        // 
        showConfirm.Appearance = Appearance.Button;
        showConfirm.BackColor = Color.White;
        showConfirm.Cursor = Cursors.Hand;
        showConfirm.Dock = DockStyle.Right;
        showConfirm.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        showConfirm.FlatAppearance.CheckedBackColor = Color.FromArgb(219, 234, 254);
        showConfirm.FlatStyle = FlatStyle.Flat;
        showConfirm.Location = new Point(380, 0);
        showConfirm.Name = "showConfirm";
        showConfirm.Size = new Size(36, 29);
        showConfirm.TabIndex = 1;
        showConfirm.TabStop = false;
        showConfirm.Text = "👁";
        showConfirm.TextAlign = ContentAlignment.MiddleCenter;
        showConfirm.UseVisualStyleBackColor = false;
        // 
        // confirmHost
        // 
        confirmHost.BackColor = Color.Transparent;
        confirmHost.Controls.Add(confirm);
        confirmHost.Controls.Add(showConfirm);
        confirmHost.Dock = DockStyle.Top;
        confirmHost.Location = new Point(0, 181);
        confirmHost.Margin = new Padding(0, 0, 0, 2);
        confirmHost.Name = "confirmHost";
        confirmHost.Size = new Size(416, 29);
        confirmHost.TabIndex = 8;
        // 
        // errConfirm
        // 
        errConfirm.AutoSize = true;
        errConfirm.Font = new Font("Segoe UI", 8.5F);
        errConfirm.ForeColor = Color.FromArgb(220, 38, 38);
        errConfirm.Location = new Point(0, 0);
        errConfirm.Margin = new Padding(0, 0, 0, 4);
        errConfirm.Name = "errConfirm";
        errConfirm.Size = new Size(100, 23);
        errConfirm.TabIndex = 9;
        errConfirm.UseMnemonic = false;
        errConfirm.Visible = false;
        // 
        // ruleLength
        // 
        ruleLength.AutoSize = true;
        ruleLength.Font = new Font("Segoe UI", 8.5F);
        ruleLength.ForeColor = Color.FromArgb(100, 116, 139);
        ruleLength.Location = new Point(0, 216);
        ruleLength.Margin = new Padding(0, 4, 0, 0);
        ruleLength.Name = "ruleLength";
        ruleLength.Size = new Size(117, 20);
        ruleLength.TabIndex = 10;
        ruleLength.Tag = "Ít nhất 12 ký tự";
        ruleLength.Text = "• Ít nhất 12 ký tự";
        // 
        // ruleUpper
        // 
        ruleUpper.AutoSize = true;
        ruleUpper.Font = new Font("Segoe UI", 8.5F);
        ruleUpper.ForeColor = Color.FromArgb(100, 116, 139);
        ruleUpper.Location = new Point(0, 240);
        ruleUpper.Margin = new Padding(0, 4, 0, 0);
        ruleUpper.Name = "ruleUpper";
        ruleUpper.Size = new Size(151, 20);
        ruleUpper.TabIndex = 11;
        ruleUpper.Tag = "Có chữ in hoa (A–Z)";
        ruleUpper.Text = "• Có chữ in hoa (A–Z)";
        // 
        // ruleLower
        // 
        ruleLower.AutoSize = true;
        ruleLower.Font = new Font("Segoe UI", 8.5F);
        ruleLower.ForeColor = Color.FromArgb(100, 116, 139);
        ruleLower.Location = new Point(0, 264);
        ruleLower.Margin = new Padding(0, 4, 0, 0);
        ruleLower.Name = "ruleLower";
        ruleLower.Size = new Size(154, 20);
        ruleLower.TabIndex = 12;
        ruleLower.Tag = "Có chữ thường (a–z)";
        ruleLower.Text = "• Có chữ thường (a–z)";
        // 
        // ruleDigit
        // 
        ruleDigit.AutoSize = true;
        ruleDigit.Font = new Font("Segoe UI", 8.5F);
        ruleDigit.ForeColor = Color.FromArgb(100, 116, 139);
        ruleDigit.Location = new Point(0, 288);
        ruleDigit.Margin = new Padding(0, 4, 0, 0);
        ruleDigit.Name = "ruleDigit";
        ruleDigit.Size = new Size(122, 20);
        ruleDigit.TabIndex = 13;
        ruleDigit.Tag = "Có chữ số (0–9)";
        ruleDigit.Text = "• Có chữ số (0–9)";
        // 
        // ruleMatch
        // 
        ruleMatch.AutoSize = true;
        ruleMatch.Font = new Font("Segoe UI", 8.5F);
        ruleMatch.ForeColor = Color.FromArgb(100, 116, 139);
        ruleMatch.Location = new Point(0, 312);
        ruleMatch.Margin = new Padding(0, 4, 0, 0);
        ruleMatch.Name = "ruleMatch";
        ruleMatch.Size = new Size(207, 20);
        ruleMatch.TabIndex = 14;
        ruleMatch.Tag = "Nhập lại khớp mật khẩu mới";
        ruleMatch.Text = "• Nhập lại khớp mật khẩu mới";
        // 
        // mustChange
        // 
        mustChange.AutoSize = true;
        mustChange.CheckState = CheckState.Checked;
        mustChange.Checked = true;
        mustChange.Location = new Point(0, 342);
        mustChange.Margin = new Padding(0, 10, 0, 0);
        mustChange.Name = "mustChange";
        mustChange.Size = new Size(327, 25);
        mustChange.TabIndex = 15;
        mustChange.Text = "Bắt buộc đổi mật khẩu ở lần đăng nhập tới";
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblAccount, 0, 0);
        fields.Controls.Add(lblCurrent, 0, 1);
        fields.Controls.Add(currentHost, 0, 2);
        fields.Controls.Add(errCurrent, 0, 3);
        fields.Controls.Add(lblNewPassword, 0, 4);
        fields.Controls.Add(newPasswordHost, 0, 5);
        fields.Controls.Add(errNew, 0, 6);
        fields.Controls.Add(lblConfirm, 0, 7);
        fields.Controls.Add(confirmHost, 0, 8);
        fields.Controls.Add(errConfirm, 0, 9);
        fields.Controls.Add(ruleLength, 0, 10);
        fields.Controls.Add(ruleUpper, 0, 11);
        fields.Controls.Add(ruleLower, 0, 12);
        fields.Controls.Add(ruleDigit, 0, 13);
        fields.Controls.Add(ruleMatch, 0, 14);
        fields.Controls.Add(mustChange, 0, 15);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(22, 18);
        fields.Name = "fields";
        fields.RowCount = 16;
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.Size = new Size(416, 367);
        fields.TabIndex = 0;
        // 
        // ok
        // 
        ok.BackColor = Color.FromArgb(37, 99, 235);
        ok.Cursor = Cursors.Hand;
        ok.FlatAppearance.BorderSize = 0;
        ok.FlatStyle = FlatStyle.Flat;
        ok.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        ok.ForeColor = Color.White;
        ok.Location = new Point(298, 0);
        ok.Margin = new Padding(0, 0, 8, 0);
        ok.Name = "ok";
        ok.Size = new Size(110, 36);
        ok.TabIndex = 0;
        ok.Text = "Đặt lại";
        ok.UseVisualStyleBackColor = false;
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
        cancel.Location = new Point(200, 0);
        cancel.Margin = new Padding(0, 0, 8, 0);
        cancel.Name = "cancel";
        cancel.Size = new Size(90, 36);
        cancel.TabIndex = 1;
        cancel.Text = "Hủy";
        cancel.UseVisualStyleBackColor = false;
        // 
        // buttons
        // 
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        buttons.Dock = DockStyle.Bottom;
        buttons.FlowDirection = FlowDirection.RightToLeft;
        buttons.Location = new Point(22, 460);
        buttons.Name = "buttons";
        buttons.Size = new Size(416, 42);
        buttons.TabIndex = 1;
        // 
        // AdminPasswordResetDialog
        // 
        AcceptButton = ok;
        BackColor = Color.White;
        CancelButton = cancel;
        ClientSize = new Size(460, 520);
        Controls.Add(fields);
        Controls.Add(buttons);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AdminPasswordResetDialog";
        Padding = new Padding(22, 18, 22, 18);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Đặt lại mật khẩu";
        currentHost.ResumeLayout(false);
        currentHost.PerformLayout();
        newPasswordHost.ResumeLayout(false);
        newPasswordHost.PerformLayout();
        confirmHost.ResumeLayout(false);
        confirmHost.PerformLayout();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        buttons.ResumeLayout(false);
        buttons.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TableLayoutPanel fields;
    private FlowLayoutPanel buttons;
    private Label lblAccount;
    private Label lblCurrent;
    private Panel currentHost;
    private Label errCurrent;
    private Label lblNewPassword;
    private Panel newPasswordHost;
    private Label errNew;
    private Label lblConfirm;
    private Panel confirmHost;
    private Label errConfirm;
    private Label ruleLength;
    private Label ruleUpper;
    private Label ruleLower;
    private Label ruleDigit;
    private Label ruleMatch;
    private CheckBox mustChange;
    private TextBox current;
    private CheckBox showCurrent;
    private TextBox newPassword;
    private CheckBox showNewPassword;
    private TextBox confirm;
    private CheckBox showConfirm;
    private Button ok;
    private Button cancel;
}
