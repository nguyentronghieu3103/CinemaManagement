using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    /// <summary>
    /// Phiếu nhập kho bắp nước. Máy chủ ghi trong một transaction: tạo món mới (nếu chọn) rồi cộng số lượng vào tồn kho.
    /// Món mới được tạo với giá 0 đ và tắt bán ở quầy và web cho đến khi Quản lý đặt giá.
    /// </summary>
    public partial class ImportFnBModal : Form
    {
        private sealed record ProductItem(ManagerProductRow Product)
        {
            public override string ToString() =>
                $"{Product.Code} · {Product.Name} (tồn {Product.Stock:N0})" + (Product.IsActive ? string.Empty : " – ngừng KD");
        }

        private sealed record CategoryItem(string Code)
        {
            public override string ToString() => ManagerProductCategory.Display(Code);
        }

        private readonly InternalManagerApiClient? api;
        private readonly IReadOnlyList<ManagerProductRow> products = Array.Empty<ManagerProductRow>();
        private readonly CancellationTokenSource lifetime = new();
        private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public ImportFnBModal()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal ImportFnBModal(InternalManagerApiClient api, IReadOnlyList<ManagerProductRow> products, string? supplier) : this()
        {
            this.api = api;
            this.products = products;
            Load += async (_, _) =>
            {
                await LoadSuppliersAsync(supplier);
                LoadCatalog();
            };
        }

        private void SetupRuntime()
        {
            // Cho phép gõ tên nhà cung cấp mới.
            cboSupplier.DropDownStyle = ComboBoxStyle.DropDown;
            cboSupplier.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            cboSupplier.AutoCompleteSource = AutoCompleteSource.ListItems;
            cboNewCategory.Items.Clear();
            foreach (string category in ManagerProductCategory.All)
                cboNewCategory.Items.Add(new CategoryItem(category));
            cboNewCategory.SelectedIndex = 0;
            numPrice.Increment = 1_000;

            cboSupplier.TextChanged += (_, __) => LoadCatalog();
            rbExisting.CheckedChanged += (_, __) => ToggleMode();
            rbNew.CheckedChanged += (_, __) => ToggleMode();

            void UpdateTotal(object? s, EventArgs e) => lblTotal.Text = $"Tổng tiền phiếu = Số lượng x Đơn giá nhập: {(numQty.Value * numPrice.Value):N0} đ";
            numQty.ValueChanged += UpdateTotal;
            numPrice.ValueChanged += UpdateTotal;
            UpdateTotal(null, EventArgs.Empty);

            cboSupplier.Validating += (_, _) => errors.SetError(cboSupplier,
                string.IsNullOrWhiteSpace(cboSupplier.Text) ? "Nhập nhà cung cấp." :
                cboSupplier.Text.Trim().Length > 160 ? "Tối đa 160 ký tự." : string.Empty);
            txtNewName.Validating += (_, _) => errors.SetError(txtNewName,
                rbNew.Checked && string.IsNullOrWhiteSpace(txtNewName.Text) ? "Nhập tên món mới." : string.Empty);
            cboItem.Validating += (_, _) => errors.SetError(cboItem,
                rbExisting.Checked && cboItem.SelectedItem is null ? "Chọn món cần nhập." : string.Empty);

            btnCancel.CausesValidation = false;
            btnCancel.Click += (_, __) => { DialogResult = DialogResult.Cancel; Close(); };
            btnConfirm.Click += async (_, __) => await ConfirmAsync();
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); errors.Dispose(); };
            ToggleMode();
        }

        private async Task LoadSuppliersAsync(string? selected)
        {
            if (api is null)
                return;
            await ManagerUi.RunAsync(this, async () =>
            {
                var suppliers = await api.GetSuppliersAsync(lifetime.Token);
                cboSupplier.Items.Clear();
                cboSupplier.Items.AddRange(suppliers.Cast<object>().ToArray());
                if (selected is not null)
                    cboSupplier.Text = selected;
                else if (cboSupplier.Items.Count > 0)
                    cboSupplier.SelectedIndex = 0;
            }, "Chưa tải được danh sách nhà cung cấp.");
        }

        /// <summary>Món từng nhập từ nhà cung cấp đang chọn được xếp lên đầu.</summary>
        private void LoadCatalog()
        {
            var previous = (cboItem.SelectedItem as ProductItem)?.Product.Id;
            string supplier = cboSupplier.Text.Trim();
            cboItem.BeginUpdate();
            cboItem.Items.Clear();
            foreach (var product in products
                         .OrderByDescending(item => string.Equals(item.LastSupplier, supplier, StringComparison.OrdinalIgnoreCase))
                         .ThenBy(item => item.Name))
                cboItem.Items.Add(new ProductItem(product));
            cboItem.EndUpdate();
            for (int i = 0; i < cboItem.Items.Count; i++)
                if (((ProductItem)cboItem.Items[i]!).Product.Id == previous)
                    cboItem.SelectedIndex = i;
            if (cboItem.SelectedIndex < 0 && cboItem.Items.Count > 0)
                cboItem.SelectedIndex = 0;
        }

        private void ToggleMode()
        {
            bool isNew = rbNew.Checked;
            cboItem.Visible = !isNew;
            txtNewName.Visible = isNew;
            cboNewCategory.Visible = isNew;
        }

        private async Task ConfirmAsync()
        {
            if (api is null)
            {
                Close();
                return;
            }

            if (!ValidateChildren(ValidationConstraints.Visible))
                return;

            ManagerImportLine line;
            if (rbNew.Checked)
            {
                if (cboNewCategory.SelectedItem is not CategoryItem category)
                    return;
                line = new ManagerImportLine(null, txtNewName.Text.Trim(), category.Code, (int)numQty.Value, numPrice.Value);
            }
            else
            {
                if (cboItem.SelectedItem is not ProductItem item)
                    return;
                line = new ManagerImportLine(item.Product.Id, null, null, (int)numQty.Value, numPrice.Value);
            }

            btnConfirm.Enabled = false;
            ManagerImportResult? result = null;
            bool saved = await ManagerUi.RunAsync(this, async () =>
            {
                result = await api.ImportStockAsync(
                    new ManagerImportInput(cboSupplier.Text.Trim(), null, new[] { line }), lifetime.Token);
            });
            if (saved && result is not null)
            {
                MessageBox.Show(this, $"Đã lập phiếu {result.Code}: nhập {line.Quantity:N0} × {line.UnitCost:N0} đ. Tồn kho đã được cộng." +
                                      (rbNew.Checked ? "\nMón mới chưa bán ở đâu. Hãy đặt giá rồi mở bán tại quầy hoặc trên web." : string.Empty),
                    "Nhập kho", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                btnConfirm.Enabled = true;
            }
        }
    }
}
