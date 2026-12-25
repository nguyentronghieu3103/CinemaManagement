using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members;

/// <summary>Quản lý sửa hồ sơ thành viên. Khách có tài khoản web thì số điện thoại và email do Admin đổi.</summary>
internal sealed class EditMemberModal : Form
{
    private readonly InternalManagerApiClient api;
    private readonly ManagerMemberRow member;
    private readonly CancellationTokenSource lifetime = new();
    private readonly TextBox name = new() { MaxLength = 120 };
    private readonly DateTimePicker birth = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", ShowCheckBox = true };
    private readonly ComboBox gender = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly bool birthWasShown;
    private readonly TextBox phone = new() { MaxLength = 10 };
    private readonly TextBox email = new() { MaxLength = 254 };
    private readonly TextBox reason = new() { MaxLength = 400, PlaceholderText = "Bắt buộc khi đổi số điện thoại hoặc email" };
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly Button save = UiTheme.PrimaryButton("Lưu");

    internal EditMemberModal(InternalManagerApiClient api, ManagerMemberRow member)
    {
        this.api = api;
        this.member = member;
        Text = "Sửa hồ sơ - " + member.Code;
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 484);

        int y = 14;
        foreach (var (label, input) in new (string, Control)[]
                 { ("Họ tên", name), ("Ngày sinh", birth), ("Giới tính", gender), ("Số điện thoại", phone), ("Email", email), ("Lý do", reason) })
        {
            Controls.Add(new Label { Text = label, Bounds = new Rectangle(20, y, 380, 20) });
            input.SetBounds(20, y + 22, 380, 26);
            Controls.Add(input);
            y += 60;
        }
        Controls.Add(new Label
        {
            Bounds = new Rectangle(20, y, 380, 48), ForeColor = UiTheme.TextMuted,
            Text = member.HasWebAccount ? "Khách đã có tài khoản web nên số điện thoại và email do Admin đổi."
                : "Khách chưa có tài khoản web. Đổi số điện thoại hoặc email thì phải ghi lý do."
        });

        birth.MaxDate = CustomerProfileRules.LatestBirthDate.ToDateTime(TimeOnly.MinValue);
        birth.MinDate = CustomerProfileRules.EarliestBirthDate.ToDateTime(TimeOnly.MinValue);
        var value = member.BirthDate?.ToDateTime(TimeOnly.MinValue);
        bool valid = value >= birth.MinDate && value <= birth.MaxDate;
        birth.Value = valid ? value!.Value : birth.MaxDate;
        birth.Checked = valid;
        birthWasShown = valid;
        gender.Items.AddRange(["Chưa chọn", "Nam", "Nữ", "Khác"]);
        gender.SelectedIndex = member.Gender switch { "Male" => 1, "Female" => 2, "Other" => 3, _ => 0 };
        name.Text = member.Name;
        phone.Text = member.Phone;
        email.Text = member.Email ?? string.Empty;
        phone.Enabled = email.Enabled = reason.Enabled = !member.HasWebAccount;

        save.SetBounds(190, 434, 90, 36);
        var back = UiTheme.SecondaryButton("Hủy thao tác");
        back.SetBounds(290, 434, 110, 36);
        back.DialogResult = DialogResult.Cancel;
        CancelButton = back;
        Controls.AddRange([save, back]);
        foreach (var input in new[] { name, phone, email, reason })
            input.TextChanged += (_, _) =>
            {
                errors.SetError(input, string.Empty);
                UpdateState();
            };
        phone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
        save.Click += async (_, _) => await SaveAsync();
        FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); errors.Dispose(); };
        UpdateState();
    }

    private void UpdateState()
    {
        bool contactChanged = phone.Text.Trim() != member.Phone ||
            !string.Equals(email.Text.Trim(), member.Email ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        save.Enabled = name.Text.Trim().Length > 0 && (!contactChanged || reason.Text.Trim().Length > 0);
    }

    /// <summary>Thông tin giữ nguyên như đã lưu thì không kiểm tra lại, để hồ sơ cũ vẫn sửa được phần khác.</summary>
    private bool ValidateInput()
    {
        errors.Clear();
        string newName = name.Text.Trim(), newPhone = phone.Text.Trim(), newEmail = email.Text.Trim();
        if (newName != member.Name && !CustomerProfileRules.IsNameValid(newName))
            errors.SetError(name, CustomerProfileRules.NameMessage);
        if (newPhone != member.Phone && !CustomerPhoneRules.IsValid(newPhone))
            errors.SetError(phone, CustomerPhoneRules.InvalidNumberMessage);
        if (newEmail.Length > 0 && !string.Equals(newEmail, member.Email, StringComparison.OrdinalIgnoreCase) &&
            !CustomerProfileRules.IsEmailValid(newEmail))
            errors.SetError(email, CustomerProfileRules.EmailMessage);
        return !errors.HasErrors;
    }

    private async Task SaveAsync()
    {
        if (!ValidateInput())
            return;
        save.Enabled = false;
        var input = new ManagerMemberEdit(name.Text.Trim(), birth.Checked ? DateOnly.FromDateTime(birth.Value) : null,
            phone.Text.Trim(), email.Text.Trim(), reason.Text.Trim(),
            // Chỉ xóa khi người dùng bỏ tích một ngày đã hiện trên form; ngày cũ ngoài khoảng cho phép được giữ lại.
            ClearBirthDate: birthWasShown && !birth.Checked,
            Gender: gender.SelectedIndex switch { 1 => "Male", 2 => "Female", 3 => "Other", _ => string.Empty });
        if (await ManagerUi.RunAsync(this, () => api.EditMemberAsync(member.Id, input, lifetime.Token)))
            DialogResult = DialogResult.OK;
        else if (!IsDisposed)
            UpdateState();
    }
}
