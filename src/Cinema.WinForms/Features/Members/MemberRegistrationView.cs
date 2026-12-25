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
        txtPhone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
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

        if (fullName.Length < 2)
        {
            var anchor = FieldAnchor(txtFullName);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, "Vui lòng nhập họ tên đầy đủ (tối thiểu 2 ký tự).");
            valid = false;
        }
        if (!System.Text.RegularExpressions.Regex.IsMatch(phone, @"^0[0-9]{9}$"))
        {
            var anchor = FieldAnchor(txtPhone);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
            valid = false;
        }
        if (email.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            var anchor = FieldAnchor(txtEmail);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, "Email không đúng định dạng (vd: ten@domain.com).");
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
        dtpBirthDate.Value = DateTime.Today;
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
