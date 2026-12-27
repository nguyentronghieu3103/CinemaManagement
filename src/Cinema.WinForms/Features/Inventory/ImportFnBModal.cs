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

        private sealed record ReceiptLine(string Name, ManagerImportLine Input);

        private readonly InternalManagerApiClient? api;
        private readonly IReadOnlyList<ManagerProductRow> products = Array.Empty<ManagerProductRow>();
        private readonly CancellationTokenSource lifetime = new();
        private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private readonly List<ReceiptLine> lines = [];
        private bool detailsExpanded;
        private bool saving;
        private int? editingRow;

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
            txtNote.MaxLength = ManagerImportInput.MaxNoteLength;
            errors.ContainerControl = this;

            cboSupplier.TextChanged += (_, __) => LoadCatalog();
            chkShowAllProducts.CheckedChanged += (_, _) => LoadCatalog();
            rbNew.CheckedChanged += (_, __) => ToggleMode();

            UiTheme.StyleGrid(gridLines);
            gridLines.ReadOnly = true;
            gridLines.AllowUserToAddRows = false;
            gridLines.AllowUserToDeleteRows = false;
            gridLines.MultiSelect = false;
            gridLines.RowHeadersVisible = false;
            gridLines.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridLines.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            foreach (var (title, weight) in new[] { ("Món", 36F), ("SL", 12F), ("Đơn giá nhập", 26F), ("Thành tiền", 26F) })
                gridLines.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = title, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable
                });
            for (int i = 1; i < gridLines.Columns.Count; i++)
                gridLines.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            gridLines.SelectionChanged += (_, _) => UpdateLineButtons();
            btnAddLine.Click += (_, _) => AddOrUpdateLine();
            btnEditLine.Click += (_, _) => EditSelectedLine();
            btnRemoveLine.Click += (_, _) =>
            {
                if (gridLines.CurrentRow is { } row)
                {
                    lines.RemoveAt(row.Index);
                    RenderLines();
                }
            };
            btnCancelEdit.Click += (_, _) => ResetLineEditor();

            btnCancel.CausesValidation = false;
            btnCancel.Click += (_, __) => { DialogResult = DialogResult.Cancel; Close(); };
            btnConfirm.Click += async (_, __) => await ConfirmAsync();
            FormClosing += (_, e) => e.Cancel |= saving;
            FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); errors.Dispose(); };
            ToggleMode();
            RenderLines();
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

        /// <summary>Lọc món theo nhà cung cấp của lần nhập gần nhất, giống bộ lọc danh mục kho.</summary>
        private void LoadCatalog()
        {
            var previous = (cboItem.SelectedItem as ProductItem)?.Product.Id;
            string supplier = cboSupplier.Text.Trim();
            bool showAll = chkShowAllProducts.Checked || supplier.Length == 0;
            cboItem.BeginUpdate();
            cboItem.Items.Clear();
            foreach (var product in products
                         .Where(item => showAll || string.Equals(item.LastSupplier, supplier, StringComparison.OrdinalIgnoreCase))
                         .OrderBy(item => item.Name))
                cboItem.Items.Add(new ProductItem(product));
            cboItem.EndUpdate();
            cboItem.SelectedItem = cboItem.Items.Cast<ProductItem>().FirstOrDefault(item => item.Product.Id == previous);
            errors.SetError(cboItem, string.Empty);
        }

        private void ToggleMode()
        {
            bool isNew = rbNew.Checked;
            cboItem.Visible = !isNew;
            chkShowAllProducts.Visible = !isNew;
            txtNewName.Visible = isNew;
            cboNewCategory.Visible = isNew;
            lblItem.Text = isNew ? "Tên món và phân loại" : "Chọn sản phẩm";
            pnlNewDetails.Visible = isNew;
            if (isNew == detailsExpanded)
                return;

            int offset = isNew ? pnlNewDetails.Height : -pnlNewDetails.Height;
            detailsExpanded = isNew;
            SuspendLayout();
            foreach (Control control in new Control[] { lblQty, numQty, lblPrice, numPrice, btnAddLine, btnCancelEdit })
                control.Top += offset;
            ResumeLayout();
        }

        private void AddOrUpdateLine()
        {
            if (!btnAddLine.Enabled)
                return;

            errors.Clear();
            if (numQty.Value != decimal.Truncate(numQty.Value) || numPrice.Value != decimal.Truncate(numPrice.Value))
            {
                errors.SetError(numQty.Value != decimal.Truncate(numQty.Value) ? numQty : numPrice,
                    "Số lượng nhập và đơn giá nhập phải là số nguyên.");
                return;
            }
            ReceiptLine line;
            if (rbNew.Checked)
            {
                string name = txtNewName.Text.Trim();
                if (name.Length == 0 || cboNewCategory.SelectedItem is not CategoryItem category)
                {
                    errors.SetError(txtNewName, "Nhập tên và chọn phân loại món mới.");
                    return;
                }
                if (products.FirstOrDefault(product => ManagerProductName.Same(product.Name, name)) is { } match)
                {
                    errors.SetError(txtNewName, $"Món này đã có (mã {match.Code}). Chuyển sang Chọn món trong danh mục và bật Hiện tất cả món.");
                    return;
                }
                if (lines.Where((other, i) => i != editingRow && other.Input.ProductId is null)
                    .Any(other => ManagerProductName.Same(other.Name, name)))
                {
                    errors.SetError(txtNewName, "Món mới này đã có trong phiếu. Sửa số lượng ở dòng đó.");
                    return;
                }
                line = new(name, new ManagerImportLine(null, name, category.Code, (int)numQty.Value, numPrice.Value,
                    txtNewDescription.Text, txtNewImageUrl.Text));
            }
            else
            {
                if (cboItem.SelectedItem is not ProductItem item)
                {
                    errors.SetError(cboItem, cboItem.Items.Count == 0 && !chkShowAllProducts.Checked
                        ? "Nhà cung cấp này chưa có món trong danh sách. Bật Hiện tất cả món để chọn."
                        : "Chọn món cần nhập.");
                    return;
                }
                line = new(item.Product.Name, new ManagerImportLine(item.Product.Id, null, null, (int)numQty.Value, numPrice.Value));
            }

            if (numPrice.Value == 0 && MessageBox.Show(this, $"Đơn giá nhập của \"{line.Name}\" đang là 0 đ. Vẫn ghi vào phiếu?",
                    "Đơn giá nhập", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                numPrice.Focus();
                return;
            }

            int index = editingRow ?? lines.Count;
            if (editingRow is not null)
                lines[index] = line;
            else
                lines.Add(line);
            ResetLineEditor();
            RenderLines(index);
        }

        private void EditSelectedLine()
        {
            if (gridLines.CurrentRow is not { } row)
                return;

            errors.Clear();
            editingRow = row.Index;
            var line = lines[row.Index].Input;
            rbNew.Checked = line.ProductId is null;
            rbExisting.Checked = !rbNew.Checked;
            if (line.ProductId is int productId && !cboItem.Items.Cast<ProductItem>().Any(item => item.Product.Id == productId))
                chkShowAllProducts.Checked = true;
            cboItem.SelectedItem = cboItem.Items.Cast<ProductItem>().FirstOrDefault(item => item.Product.Id == line.ProductId);
            cboNewCategory.SelectedItem = new CategoryItem(line.NewProductCategory ?? ManagerProductCategory.All[0]);
            txtNewName.Text = line.NewProductName ?? string.Empty;
            txtNewDescription.Text = line.NewProductDescription ?? string.Empty;
            txtNewImageUrl.Text = line.NewProductImageUrl ?? string.Empty;
            numQty.Value = line.Quantity;
            numPrice.Value = line.UnitCost;
            UpdateLineButtons();
            numQty.Focus();
        }

        private void ResetLineEditor()
        {
            editingRow = null;
            cboItem.SelectedIndex = -1;
            txtNewName.Clear();
            txtNewDescription.Clear();
            txtNewImageUrl.Clear();
            numQty.Value = 1;
            numPrice.Value = 0;
            errors.Clear();
            UpdateLineButtons();
        }

        private void RenderLines(int selectedIndex = -1)
        {
            gridLines.Rows.Clear();
            foreach (var line in lines)
                gridLines.Rows.Add(line.Name, $"{line.Input.Quantity:N0}", ManagerUi.Money(line.Input.UnitCost),
                    ManagerUi.Money(line.Input.Quantity * line.Input.UnitCost));
            if (selectedIndex >= 0)
                gridLines.CurrentCell = gridLines.Rows[selectedIndex].Cells[0];
            lblLines.Text = $"Các món trong phiếu ({lines.Count}/{ManagerImportInput.MaxLines})";
            lblTotal.Text = $"Tổng tiền phiếu: {ManagerUi.Money(lines.Sum(line => line.Input.Quantity * line.Input.UnitCost))}";
            UpdateLineButtons();
        }

        private void UpdateLineButtons()
        {
            bool editing = editingRow is not null;
            btnAddLine.Text = editing ? "Cập nhật dòng" : "Thêm dòng";
            btnAddLine.Enabled = !saving && (editing || lines.Count < ManagerImportInput.MaxLines);
            btnEditLine.Enabled = btnRemoveLine.Enabled = !saving && !editing && gridLines.CurrentRow is not null;
            btnCancelEdit.Text = editing ? "Bỏ sửa" : "Bỏ nhập";
            btnCancelEdit.Enabled = !saving;
        }

        private async Task ConfirmAsync()
        {
            if (api is null || saving)
                return;

            errors.Clear();
            string supplier = cboSupplier.Text.Trim();
            if (supplier.Length is 0 or > 160)
            {
                errors.SetError(cboSupplier, "Nhập tên nhà cung cấp (tối đa 160 ký tự).");
                return;
            }
            if (editingRow is not null || (rbNew.Checked ? !string.IsNullOrWhiteSpace(txtNewName.Text) : cboItem.SelectedItem is not null))
            {
                errors.SetError(gridLines, "Bấm Thêm dòng hoặc Cập nhật dòng cho món đang nhập trước khi lưu phiếu.");
                return;
            }
            if (lines.Count == 0)
            {
                errors.SetError(gridLines, "Thêm ít nhất một món vào phiếu.");
                return;
            }

            var input = new ManagerImportInput(supplier, txtNote.Text.Trim(), lines.Select(line => line.Input).ToArray());
            saving = true;
            btnConfirm.Enabled = false;
            btnCancel.Enabled = false;
            UpdateLineButtons();
            ManagerImportResult? result = null;
            try
            {
                await ManagerUi.RunAsync(this, async () => result = await api.ImportStockAsync(input, lifetime.Token),
                    "Chưa xác nhận được kết quả lưu. Kiểm tra lịch sử kho trước khi gửi lại phiếu.");
            }
            finally
            {
                saving = false;
                btnConfirm.Enabled = btnCancel.Enabled = true;
                UpdateLineButtons();
            }
            if (result is not null)
            {
                MessageBox.Show(this, $"Đã lập phiếu {result.Code} gồm {input.Lines.Count} dòng. Tồn kho đã được cộng." +
                                      (input.Lines.Any(line => line.ProductId is null) ? "\nMón mới được tạo ở trạng thái chưa mở bán." : string.Empty),
                    "Nhập kho", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
