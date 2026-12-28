using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members;

/// <summary>Quản lý sửa hồ sơ thành viên. Khách có tài khoản web thì số điện thoại và email do Admin đổi.</summary>
internal sealed partial class EditMemberModal : Form
{
    private readonly InternalManagerApiClient api;
    private readonly ManagerMemberRow member;
    private readonly CancellationTokenSource lifetime = new();
    private readonly bool birthWasShown;
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    internal EditMemberModal(InternalManagerApiClient api, ManagerMemberRow member)
    {
        InitializeComponent();
        this.api = api;
        this.member = member;
        Text = "Sửa hồ sơ - " + member.Code;
        note.Text = member.HasWebAccount ? "Khách đã có tài khoản web nên số điện thoại và email do Admin đổi."
            : "Khách chưa có tài khoản web. Đổi số điện thoại hoặc email thì phải ghi lý do.";

        birth.MaxDate = CustomerProfileRules.LatestBirthDate.ToDateTime(TimeOnly.MinValue);
        birth.MinDate = CustomerProfileRules.EarliestBirthDate.ToDateTime(TimeOnly.MinValue);
        var value = member.BirthDate?.ToDateTime(TimeOnly.MinValue);
        bool valid = value >= birth.MinDate && value <= birth.MaxDate;
        birth.Value = valid ? value!.Value : birth.MaxDate;
        birth.Checked = valid;
        birthWasShown = valid;
        gender.SelectedIndex = member.Gender switch { "Male" => 1, "Female" => 2, "Other" => 3, _ => 0 };
        name.Text = member.Name;
        phone.Text = member.Phone;
        email.Text = member.Email ?? string.Empty;
        phone.Enabled = email.Enabled = reason.Enabled = !member.HasWebAccount;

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
