using System;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    /// <summary>Sửa thông tin, giá và nơi bán (quầy, web) của một món.</summary>
    public partial class EditFnBPriceModal : Form
    {
        private sealed record CategoryItem(string Code)
        {
            public override string ToString() => ManagerProductCategory.Display(Code);
        }

        private const string FreePriceError = "Giá sau giảm phải lớn hơn 0 đ khi món đang mở bán.";

        private readonly InternalManagerApiClient? api;
        private readonly ManagerProductRow? product;
        private readonly CancellationTokenSource lifetime = new();
        private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public EditFnBPriceModal()
        {
            InitializeComponent();
            SetupRuntime();
        }

        /// <param name="sale">Trạng thái bán muốn bật sẵn, khi mở từ nút mở bán của món chưa có giá.</param>
        internal EditFnBPriceModal(InternalManagerApiClient api, ManagerProductRow product, ManagerProductSaleInput? sale = null) : this()
        {
            this.api = api;
            this.product = product;
            numBasePrice.Value = Math.Min(numBasePrice.Maximum, product.ListPrice);
            numDiscount.Value = Math.Min(numDiscount.Maximum, product.Discount);
            chkPos.Checked = sale?.AtPos ?? product.SellsAtPos;
            chkOnline.Checked = sale?.Online ?? product.SellsOnline;
            Text = "Sửa món - " + product.Name;
            txtName.Text = product.Name;
            txtCode.Text = product.Code;
            txtDescription.Text = product.Description ?? string.Empty;
            txtImageUrl.Text = product.ImageUrl ?? string.Empty;
            cboCategory.SelectedItem = new CategoryItem(product.Category);
            UpdatePreview(this, EventArgs.Empty);
            if (sale is not null)
                Shown += (_, _) =>
                {
                    var number = product.ListPrice == 0 ? numBasePrice : numDiscount;
                    number.Select();
                    number.Select(0, number.Text.Length);
                    errors.SetError(number, product.ListPrice == 0
                        ? "Món chưa có giá. Nhập giá rồi bấm Lưu để mở bán." : FreePriceError);
                };
        }

        private void SetupRuntime()
        {
            cboCategory.Items.AddRange(ManagerProductCategory.All.Select(code => new CategoryItem(code)).ToArray<object>());
            numBasePrice.ValueChanged += (_, _) => errors.SetError(numBasePrice, string.Empty);
            txtName.TextChanged += (_, _) => errors.SetError(txtName, string.Empty);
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
            lblPreview.Text = $"Giá bán: {Math.Max(0, numBasePrice.Value - numDiscount.Value):N0} đ";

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

            string name = txtName.Text.Trim();
            if (name.Length == 0)
                errors.SetError(txtName, "Nhập tên món.");
            if (!ValidateDiscount() || name.Length == 0 || cboCategory.SelectedItem is not CategoryItem category)
                return;
            if ((chkPos.Checked || chkOnline.Checked) && numBasePrice.Value == 0)
            {
                errors.SetError(numBasePrice, "Nhập giá lớn hơn 0 đ trước khi mở bán.");
                numBasePrice.Select();
                return;
            }
            if ((chkPos.Checked || chkOnline.Checked) && numDiscount.Value == numBasePrice.Value)
            {
                errors.SetError(numDiscount, FreePriceError);
                numDiscount.Select();
                return;
            }
            decimal listPrice = numBasePrice.Value;
            decimal? salePrice = numDiscount.Value > 0 ? listPrice - numDiscount.Value : null;
            string? imageUrl = txtImageUrl.Text == (product.ImageUrl ?? string.Empty) ? null : txtImageUrl.Text.Trim();

            btnSave.Enabled = false;
            bool saved = await ManagerUi.RunAsync(this, () => api.UpdateProductAsync(product.Id,
                new ManagerProductInput(null, name, category.Code, txtDescription.Text, listPrice, salePrice,
                    chkPos.Checked, chkOnline.Checked, product.IsActive, imageUrl), lifetime.Token));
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
    }
}
