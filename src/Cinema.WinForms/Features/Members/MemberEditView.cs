using Cinema.Shared.DTOs;
using Cinema.Shared;

namespace Cinema.WinForms.Features.Members;

public partial class MemberEditView : UserControl
{
    private readonly string nameHint;
    private readonly Color nameHintColor;
    private string savedName = string.Empty;
    private bool birthWasShown;

    public MemberEditView()
    {
        InitializeComponent();
        txtFullName.MaxLength = CustomerProfileRules.NameMaxLength;
        nameHint = lblNameHint.Text;
        nameHintColor = lblNameHint.ForeColor;
        txtFullName.TextChanged += (_, _) => ShowNameError(null);
        btnSave.Click += (_, _) => TrySave();
    }

    private void TrySave()
    {
        string name = txtFullName.Text.Trim();
        if (name != savedName && !CustomerProfileRules.IsNameValid(name))
        {
            ShowNameError(CustomerProfileRules.NameMessage);
            txtFullName.Focus();
            return;
        }
        SaveRequested?.Invoke(new PosMemberEdit(name,
            birthDatePicker.Checked ? DateOnly.FromDateTime(birthDatePicker.Value) : null,
            // Chỉ xóa khi người dùng bỏ tích một ngày đã hiện trên form; ngày cũ ngoài khoảng cho phép được giữ lại.
            ClearBirthDate: birthWasShown && !birthDatePicker.Checked,
            Gender: cmbGender.SelectedIndex switch { 1 => "Male", 2 => "Female", 3 => "Other", _ => string.Empty }));
    }

    /// <summary>Báo lỗi ngay dưới ô họ tên; null thì hiện lại dòng gợi ý.</summary>
    private void ShowNameError(string? message)
    {
        lblNameHint.Text = message ?? nameHint;
        lblNameHint.ForeColor = message is null ? nameHintColor : Color.FromArgb(220, 38, 38);
    }

    internal event EventHandler? CancelRequested;
    internal event Action<PosMemberEdit>? SaveRequested;

    internal void SetSaving(bool saving)
    {
        btnSave.Enabled = !saving;
        btnSave.Text = saving ? "Đang lưu…" : "Lưu thay đổi";
    }

    internal void ShowFor(PosMemberProfile member)
    {
        lblMemberCode.Text = member.Code;
        savedName = member.FullName;
        txtFullName.Text = member.FullName;
        ShowNameError(null);
        lblPhoneValue.Text = member.Phone;
        lblEmailValue.Text = member.Email ?? "—";
        birthDatePicker.MaxDate = DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset).Date;
        birthDatePicker.MinDate = birthDatePicker.MaxDate.AddYears(-120);
        var birth = member.BirthDate?.ToDateTime(TimeOnly.MinValue);
        bool validBirth = birth >= birthDatePicker.MinDate && birth <= birthDatePicker.MaxDate;
        birthDatePicker.Value = validBirth ? birth!.Value : birthDatePicker.MaxDate;
        birthDatePicker.Checked = validBirth;
        birthWasShown = validBirth;
        cmbGender.SelectedIndex = member.Gender switch { "Male" => 1, "Female" => 2, "Other" => 3, _ => 0 };
        lblTierValue.Text = member.Tier;
        lblTierValue.ForeColor = member.Tier == "Gold" ? Color.FromArgb(146, 64, 14) : ForeColor;
        lblPointsValue.Text = $"{member.SpendablePoints:N0} điểm";
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    internal void FocusName()
    {
        txtFullName.Select();
        txtFullName.Select(txtFullName.TextLength, 0);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateScrollSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateScrollSize();
    }

    private void UpdateScrollSize()
    {
        Size minimumSize = LogicalToDeviceUnits(new Size(740, 463));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void TxtFullName_Enter(object? sender, EventArgs e) => pnlNameFrame.BackColor = btnSave.BackColor;

    private void TxtFullName_Leave(object? sender, EventArgs e) => pnlNameFrame.BackColor = pnlEditCard.BackColor;

    private void BtnCancel_Click(object? sender, EventArgs e) => CancelRequested?.Invoke(this, EventArgs.Empty);
}
