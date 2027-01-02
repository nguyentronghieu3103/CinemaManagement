using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members;

public partial class MemberRegistrationView : UserControl
{
    private const string EmptyBirthDateFormat = "'dd/mm/yyyy'";
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly TextBox txtAiQuickFill = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9.5F),
        Margin = new Padding(0, 4, 8, 2),
        PlaceholderText = "VD: Nguyễn Văn A 0909123456 a@gmail.com 15/05/2002 nam"
    };
    private readonly Button btnAiQuickFill = UiTheme.PrimaryButton("Điền nhanh");
    private readonly Label lblAiStatus = new()
    {
        Dock = DockStyle.Bottom,
        AutoSize = false,
        Height = 18,
        Font = UiTheme.Small,
        ForeColor = UiTheme.Primary,
        Visible = false
    };

    public MemberRegistrationView()
    {
        InitializeComponent();
        BuildAiQuickFillBar();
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
        if (!CustomerProfileRules.IsEmailValid(email))
        {
            var anchor = FieldAnchor(txtEmail);
            errors.SetIconPadding(anchor, 4);
            errors.SetError(anchor, email.Length == 0 ? CustomerProfileRules.EmailRequiredMessage : CustomerProfileRules.EmailMessage);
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
    internal event Action<string>? AiQuickFillRequested;

    private void BuildAiQuickFillBar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.FromArgb(239, 246, 255),
            Padding = new Padding(14, 8, 14, 8)
        };
        bar.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, bar.ClientRectangle, Color.FromArgb(191, 219, 254), ButtonBorderStyle.Solid);

        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118F));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var badge = new Label
        {
            Text = "✨ AI Điền nhanh",
            AutoSize = true,
            BackColor = UiTheme.Primary,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
            Padding = new Padding(8, 6, 8, 6),
            Margin = new Padding(0, 3, 10, 3)
        };

        btnAiQuickFill.Dock = DockStyle.Fill;
        btnAiQuickFill.Margin = new Padding(0, 2, 0, 2);
        btnAiQuickFill.Click += (_, _) => SubmitAiQuickFill();
        txtAiQuickFill.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SubmitAiQuickFill();
            }
        };

        row.Controls.Add(badge, 0, 0);
        row.Controls.Add(txtAiQuickFill, 1, 0);
        row.Controls.Add(btnAiQuickFill, 2, 0);

        bar.Controls.Add(row);
        bar.Controls.Add(lblAiStatus);
        Controls.Add(bar);
    }

    private void SubmitAiQuickFill()
    {
        string raw = txtAiQuickFill.Text.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            SetAiQuickFillState(false, "Nhập 1 dòng thông tin khách trước khi bấm Điền nhanh.", isError: true);
            txtAiQuickFill.Focus();
            return;
        }
        AiQuickFillRequested?.Invoke(raw);
    }

    internal void SetAiQuickFillState(bool busy, string? status = null, bool isError = false)
    {
        txtAiQuickFill.Enabled = !busy;
        btnAiQuickFill.Enabled = !busy;
        btnAiQuickFill.Text = busy ? "Đang tách…" : "Điền nhanh";
        lblAiStatus.Text = status ?? string.Empty;
        lblAiStatus.ForeColor = isError ? UiTheme.Danger : UiTheme.Primary;
        lblAiStatus.Visible = !string.IsNullOrWhiteSpace(status);
    }

    internal void ApplyAiParsedMember(PosAiParseMemberResult parsed)
    {
        if (!string.IsNullOrWhiteSpace(parsed.FullName))
            txtFullName.Text = parsed.FullName;
        if (!string.IsNullOrWhiteSpace(parsed.Phone))
            txtPhone.Text = parsed.Phone;
        if (!string.IsNullOrWhiteSpace(parsed.Email))
            txtEmail.Text = parsed.Email;
        if (parsed.BirthDate is DateOnly dob)
        {
            var dt = dob.ToDateTime(TimeOnly.MinValue);
            if (dt >= dtpBirthDate.MinDate && dt <= dtpBirthDate.MaxDate)
            {
                dtpBirthDate.Value = dt;
                dtpBirthDate.Checked = true;
                dtpBirthDate.CustomFormat = "dd/MM/yyyy";
            }
        }
        if (parsed.Gender is not null)
        {
            cmbGender.SelectedIndex = parsed.Gender switch
            {
                "Male" => 1,
                "Female" => 2,
                "Other" => 3,
                _ => 0
            };
        }
        SetAiQuickFillState(false, $"✓ Đã điền tự động ({parsed.PoweredBy}). Kiểm tra lại rồi tick điều khoản để lưu.");
    }

    internal void SetSaving(bool saving)
    {
        btnSave.Enabled = !saving;
        btnSave.Text = saving ? "Đang lưu…" : "Lưu thành viên";
    }

    internal void ResetDraft()
    {
        errors.Clear();
        txtAiQuickFill.Clear();
        SetAiQuickFillState(false, null);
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
