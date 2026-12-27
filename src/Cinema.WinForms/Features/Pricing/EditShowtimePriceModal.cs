using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Pricing
{
    /// <summary>
    /// Biểu giá riêng của một suất: giá gốc theo loại ghế + phụ thu suất (suất tối, cuối tuần, 3D...).
    /// Phụ thu chung của rạp (nếu có) vẫn cộng thêm khi POS tính giá.
    /// </summary>
    public partial class EditShowtimePriceModal : Form
    {
        private readonly string code;
        private readonly InternalManagerApiClient? api;
        private readonly ManagerShowtimeRow? row;
        private readonly CancellationTokenSource lifetime = new();

        public EditShowtimePriceModal() : this(string.Empty)
        {
        }

        public EditShowtimePriceModal(string code)
        {
            this.code = code;
            InitializeComponent();
            SetupRuntime();
        }

        internal EditShowtimePriceModal(InternalManagerApiClient api, ManagerShowtimeRow row) : this(row.Code)
        {
            this.api = api;
            this.row = row;
            Text = $"Sửa Giá Suất - {row.Code} · {row.Movie} {row.StartsAt:HH:mm dd/MM} ({row.Format})";
            decimal surcharge = row.Surcharge;
            numStd.Value = Clamp(numStd, row.BaseStandard ?? (row.Standard - surcharge) ?? 0);
            numVip.Value = Clamp(numVip, row.BaseVip ?? (row.Vip - surcharge) ?? 0);
            numCouple.Value = Clamp(numCouple, row.BaseSweetbox ?? (row.Sweetbox - surcharge) ?? 0);
            numExtra.Value = Clamp(numExtra, surcharge);
            txtSurchargeName.Text = row.SurchargeName ?? string.Empty;
            bool editable = row.SalesStatus != ManagerShowtimeStatus.Cancelled && row.StartsAt > DateTimeOffset.Now;
            btnSave.Enabled = editable;
            txtSurchargeName.ReadOnly = !editable;
            if (!editable)
            {
                // Nói rõ vì sao không lưu được thay vì chỉ làm mờ nút.
                foreach (var number in new[] { numStd, numVip, numCouple, numExtra })
                    number.Enabled = false;
                Controls.Add(new Label
                {
                    Text = row.SalesStatus == ManagerShowtimeStatus.Cancelled
                        ? "Suất đã hủy nên không đổi giá được."
                        : "Suất đã bắt đầu hoặc đã chiếu xong nên không đổi giá được. Chỉ sửa giá các suất sắp chiếu.",
                    ForeColor = UiTheme.Danger, Font = UiTheme.Body, AutoSize = false,
                    Location = new Point(20, btnSave.Top - 4), Size = new Size(Math.Max(120, btnSave.Left - 30), btnSave.Height + 8)
                });
            }
            if (row.SoldTickets > 0)
                lblExtra.Text += " (vé đã bán giữ giá cũ)";
        }

        private void SetupRuntime()
        {
            Text = "Sửa Giá Suất - " + code;
            txtSurchargeName.MaxLength = ManagerPricingInput.MaxSurchargeNameLength;
            foreach (var number in new[] { numStd, numVip, numCouple, numExtra })
            {
                number.Increment = 5_000;
                number.Maximum = 10_000_000;
            }
            btnSave.Click += async (_, __) => await SaveAsync();
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        }

        private async Task SaveAsync()
        {
            if (api is null || row is null)
            {
                Close();
                return;
            }

            if (numExtra.Value > 0 && string.IsNullOrWhiteSpace(txtSurchargeName.Text))
            {
                MessageBox.Show(this, "Nhập tên phụ thu khi có tiền phụ thu.", "Biểu giá", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSurchargeName.Focus();
                return;
            }

            if (numStd.Value == 0 || numVip.Value == 0 || numCouple.Value == 0)
            {
                if (MessageBox.Show(this, "Có loại ghế đang giá 0 đ. Vẫn lưu?", "Biểu giá", MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }

            btnSave.Enabled = false;
            string? surchargeName = numExtra.Value > 0 && txtSurchargeName.Text != (row.SurchargeName ?? string.Empty)
                ? txtSurchargeName.Text.Trim() : null;
            bool saved = await ManagerUi.RunAsync(this, () => api.UpdateShowtimePricingAsync(row.Id,
                new ManagerPricingInput(numStd.Value, numVip.Value, numCouple.Value, numExtra.Value, surchargeName), lifetime.Token));
            if (saved)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                btnSave.Enabled = true;
            }
        }

        private static decimal Clamp(NumericUpDown number, decimal value) =>
            Math.Min(number.Maximum, Math.Max(number.Minimum, value));
    }
}
