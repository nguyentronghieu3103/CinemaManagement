using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    /// <summary>Sửa giá niêm yết, mức giảm khuyến mãi và công tắc mở bán tại POS của một món.</summary>
    public partial class EditFnBPriceModal : Form
    {
        private readonly string itemName;
        private readonly InternalManagerApiClient? api;
        private readonly ManagerProductRow? product;
        private readonly CancellationTokenSource lifetime = new();
        private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public EditFnBPriceModal() : this("Món F&B")
        {
        }

        public EditFnBPriceModal(string name)
        {
            this.itemName = name;
            InitializeComponent();
            SetupRuntime();
        }

        internal EditFnBPriceModal(InternalManagerApiClient api, ManagerProductRow product) : this(product.Name)
        {
            this.api = api;
            this.product = product;
            numBasePrice.Value = Math.Min(numBasePrice.Maximum, product.ListPrice);
            numDiscount.Value = Math.Min(numDiscount.Maximum, product.Discount);
            chkPos.Checked = product.IsActive && product.IsAvailableAtPos;
            UpdatePreview(this, EventArgs.Empty);
        }

        private void SetupRuntime()
        {
            Text = "Sửa Giá F&&B - " + itemName;
            numBasePrice.Increment = numDiscount.Increment = 1_000;
            numBasePrice.ValueChanged += UpdatePreview;
            numDiscount.ValueChanged += UpdatePreview;
            numDiscount.Validating += (_, _) => ValidateDiscount();
            btnCancel.CausesValidation = false;
            btnCancel.Click += (_, __) => { DialogResult = DialogResult.Cancel; Close(); };
            btnSave.Click += async (_, __) => await SaveAsync();
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); errors.Dispose(); };
        }

        private void UpdatePreview(object? sender, EventArgs e) =>
            lblPreview.Text = $"Xem trước giá thu POS: {Math.Max(0, numBasePrice.Value - numDiscount.Value):N0} đ";

        private bool ValidateDiscount()
        {
            bool invalid = numDiscount.Value > numBasePrice.Value;
            errors.SetError(numDiscount, invalid ? "Mức giảm không được lớn hơn giá niêm yết." : string.Empty);
            return !invalid;
        }

        private async Task SaveAsync()
        {
            if (api is null || product is null)
            {
                Close();
                return;
            }

            if (!ValidateDiscount())
                return;
            decimal listPrice = numBasePrice.Value;
            decimal? salePrice = numDiscount.Value > 0 ? listPrice - numDiscount.Value : null;
            if (chkPos.Checked && listPrice == 0 &&
                MessageBox.Show(this, "Món đang có giá 0 đ mà vẫn mở bán tại POS. Tiếp tục?", "Giá bắp nước",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            btnSave.Enabled = false;
            bool saved = await ManagerUi.RunAsync(this, () => api.UpdateProductPriceAsync(product.Id,
                new ManagerProductPriceInput(listPrice, salePrice, chkPos.Checked), lifetime.Token));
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

        private void numDiscount_ValueChanged(object sender, EventArgs e)
        {
        }
    }
}
