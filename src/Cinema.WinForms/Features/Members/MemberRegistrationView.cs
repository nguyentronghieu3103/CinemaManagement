using Cinema.Shared;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.Members;

public partial class MemberRegistrationView : UserControl
{
    private const string EmptyBirthDateFormat = "'dd/mm/yyyy'";
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    public MemberRegistrationView()
    {
        InitializeComponent();
        lblInitialPoints.Text = $"Bạc · {PosMemberPolicy.WelcomePoints} điểm";
        txtFullName.MaxLength = CustomerProfileRules.NameMaxLength;
        txtPhone.MaxLength = 10;
        txtEmail.MaxLength = CustomerProfileRules.EmailMaxLength;
        txtPhone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
        txtFullName.TextChanged += (_, _) => errors.SetError(FieldAnchor(txtFullName), string.Empty);
        txtPhone.TextChanged += (_, _) => errors.SetError(FieldAnchor(txtPhone), string.Empty);
        txtEmail.TextChanged += (_, _) => errors.SetError(FieldAnchor(txtEmail), string.Empty);
        chkConsent.CheckedChanged += (_, _) => errors.SetError(chkConsent, string.Empty);
        btnSave.Click += (_, _) => TrySubmit();
    }

    private static Control FieldAnchor(Control input) => input.Parent?.Parent ?? input;

    private void TrySubmit()
    {
        errors.Clear();
        bool valid = true;
        string fullName = txtFullName.Text.Trim();
        string phone = txtPhone.Text.Trim();
        string email = txtEmail.Text.Trim();

        if (!CustomerProfileRules.IsNameValid(fullName))
        {
            var anchor = FieldAnchor(txtFullName);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, CustomerProfileRules.NameMessage);
            valid = false;
        }
        if (!CustomerPhoneRules.IsValid(phone))
        {
            var anchor = FieldAnchor(txtPhone);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, CustomerPhoneRules.InvalidNumberMessage);
            valid = false;
        }
        if (email.Length > 0 && !CustomerProfileRules.IsEmailValid(email))
        {
            var anchor = FieldAnchor(txtEmail);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, CustomerProfileRules.EmailMessage);
            valid = false;
        }
        if (!chkConsent.Checked)
        {
            errors.SetIconPadding(chkConsent, 4);
            errors.SetError(chkConsent, "Vui lòng xác nhận khách hàng đồng ý điều khoản thành viên.");
            valid = false;
        }
        if (!valid)
            return;

        SaveRequested?.Invoke(new PosMemberRegistration(fullName, phone,
            email, dtpBirthDate.Checked ? DateOnly.FromDateTime(dtpBirthDate.Value) : null,
            cmbGender.SelectedIndex switch { 1 => "Male", 2 => "Female", 3 => "Other", _ => null },
            chkConsent.Checked));
    }

    internal event EventHandler? BackRequested;
    internal event Action<PosMemberRegistration>? SaveRequested;

    internal void SetSaving(bool saving)
    {
        btnSave.Enabled = !saving;
        btnSave.Text = saving ? "Đang lưu…" : "Lưu thành viên";
    }

    internal void ResetDraft()
    {
        errors.Clear();
        txtFullName.Clear();
        txtPhone.Clear();
        txtEmail.Clear();
        dtpBirthDate.MaxDate = CustomerProfileRules.LatestBirthDate.ToDateTime(TimeOnly.MinValue);
        dtpBirthDate.MinDate = CustomerProfileRules.EarliestBirthDate.ToDateTime(TimeOnly.MinValue);
        dtpBirthDate.Value = dtpBirthDate.MaxDate;
        dtpBirthDate.Checked = false;
        dtpBirthDate.CustomFormat = EmptyBirthDateFormat;
        cmbGender.SelectedIndex = 0;
        chkConsent.Checked = false;
        pnlViewport.AutoScrollPosition = Point.Empty;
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
        Size minimumSize = LogicalToDeviceUnits(new Size(680, 538));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void DtpBirthDate_ValueChanged(object? sender, EventArgs e) =>
        dtpBirthDate.CustomFormat = dtpBirthDate.Checked ? "dd/MM/yyyy" : EmptyBirthDateFormat;

    private void TextField_Enter(object? sender, EventArgs e)
    {
        if (sender is TextBox { Parent.Parent: Panel frame })
        {
            frame.BackColor = btnSave.BackColor;
        }
    }

    private void TextField_Leave(object? sender, EventArgs e)
    {
        if (sender is TextBox { Parent.Parent: Panel frame })
        {
            frame.BackColor = pnlRegistrationCard.BackColor;
        }
    }

    private void ReturnToList_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);
}
