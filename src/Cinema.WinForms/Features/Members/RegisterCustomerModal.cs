using System;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Members
{
    public partial class RegisterCustomerModal : Form
    {
        private const string EmptyBirthDateFormat = "'dd/mm/yyyy'";
        private readonly InternalPosApiClient? posApi;
        private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public RegisterCustomerModal()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal RegisterCustomerModal(InternalPosApiClient? posApi) : this()
        {
            this.posApi = posApi;
        }

        private void SetupRuntime()
        {
            errors.ContainerControl = this;
            cmbGender.SelectedIndex = 0;

            txtName.MaxLength = CustomerProfileRules.NameMaxLength;
            txtPhone.MaxLength = 10;
            txtEmail.MaxLength = CustomerProfileRules.EmailMaxLength;
            dtpBirthDate.MaxDate = CustomerProfileRules.LatestBirthDate.ToDateTime(TimeOnly.MinValue);
            dtpBirthDate.MinDate = CustomerProfileRules.EarliestBirthDate.ToDateTime(TimeOnly.MinValue);
            dtpBirthDate.Value = dtpBirthDate.MaxDate;
            dtpBirthDate.Checked = false;
            txtPhone.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
            txtName.TextChanged += (_, _) => errors.SetError(txtName, string.Empty);
            txtPhone.TextChanged += (_, _) => errors.SetError(txtPhone, string.Empty);
            txtEmail.TextChanged += (_, _) => errors.SetError(txtEmail, string.Empty);
            dtpBirthDate.ValueChanged += (_, _) =>
                dtpBirthDate.CustomFormat = dtpBirthDate.Checked ? "dd/MM/yyyy" : EmptyBirthDateFormat;
            chkConsent.CheckedChanged += (_, _) => errors.SetError(chkConsent, string.Empty);

            btnSave.Click += async (_, _) => await SaveAsync();
        }

        private async Task SaveAsync()
        {
            errors.Clear();
            string name = txtName.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string email = txtEmail.Text.Trim();

            bool valid = true;
            if (!CustomerProfileRules.IsNameValid(name))
            {
                errors.SetError(txtName, CustomerProfileRules.NameMessage);
                valid = false;
            }
            if (!CustomerPhoneRules.IsValid(phone))
            {
                errors.SetError(txtPhone, CustomerPhoneRules.InvalidNumberMessage);
                valid = false;
            }
            if (email.Length > 0 && !CustomerProfileRules.IsEmailValid(email))
            {
                errors.SetError(txtEmail, CustomerProfileRules.EmailMessage);
                valid = false;
            }
            if (!chkConsent.Checked)
            {
                errors.SetError(chkConsent, "Vui lòng xác nhận khách hàng đồng ý điều khoản thành viên.");
                valid = false;
            }
            if (!valid)
                return;

            if (posApi is null)
            {
                MessageBox.Show(this, "Chưa kết nối máy chủ để lưu hồ sơ thành viên.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnSave.Enabled = false;
            try
            {
                var input = new PosMemberRegistration(name, phone, email.Length > 0 ? email : null,
                    dtpBirthDate.Checked ? DateOnly.FromDateTime(dtpBirthDate.Value) : null,
                    cmbGender.SelectedIndex switch { 1 => "Male", 2 => "Female", 3 => "Other", _ => null },
                    chkConsent.Checked);
                bool ok = await ManagerUi.RunAsync(this, () => posApi.RegisterMemberAsync(input, CancellationToken.None),
                    "Không thể lưu hồ sơ thành viên.");
                if (!ok)
                    return;

                MessageBox.Show(this, $"Đã đăng ký thành viên \"{name}\" thành công!", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            finally
            {
                if (!IsDisposed)
                    btnSave.Enabled = true;
            }
        }
    }
}
