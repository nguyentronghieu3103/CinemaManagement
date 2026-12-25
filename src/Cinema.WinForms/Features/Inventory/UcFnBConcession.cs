using System;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    /// <summary>
    /// Danh mục bắp nước, giá bán, tồn kho và lịch sử nhập hàng, điều chỉnh tồn.
    /// Dữ liệu tự làm mới mỗi 60 giây để thấy tồn kho giảm khi nhân viên bán tại quầy;
    /// Quầy và web có công tắc bán riêng nhưng dùng chung một tồn kho.
    /// </summary>
    public partial class UcFnBConcession : UserControl
    {
        private const string AllSuppliers = "Tất cả nhà cung cấp";
        private const int ReceiptHistorySize = 200;
        private const int LowStockThreshold = 10;

        private readonly InternalManagerApiClient? api;
        private readonly CancellationTokenSource lifetime = new();
        private readonly System.Windows.Forms.Timer autoRefresh = new() { Interval = 60_000 };
        private enum SaleFilter { All, AtPos, Online, Stopped, LowStock }

        private readonly ComboBox cboCategory = ManagerUi.FilterBox(130,
            new[] { "Tất cả nhóm" }.Concat(ManagerProductCategory.All.Select(ManagerProductCategory.Display)).ToArray());
        private readonly ComboBox cboSaleState = ManagerUi.FilterBox(150,
            "Tất cả trạng thái", "Bán tại quầy", "Bán trên web", "Ngừng bán cả hai", $"Sắp hết (≤ {LowStockThreshold})");
        private readonly TextBox txtSearch = new() { Width = 200, PlaceholderText = "Tìm mã, tên món…" };
        private readonly DataGridViewButtonColumn colMAtPos = SaleColumn("colMAtPos", "Tại quầy");
        private readonly DataGridViewButtonColumn colMOnline = SaleColumn("colMOnline", "Trên web");
        private readonly DataGridViewButtonColumn colMAdjust = new()
        {
            Name = "colMAdjust", HeaderText = "", Text = "Sửa tồn", UseColumnTextForButtonValue = true, FillWeight = 65
        };
        private ManagerProductRow[] products = Array.Empty<ManagerProductRow>();
        private ManagerReceiptRow[] receipts = Array.Empty<ManagerReceiptRow>();
        private bool loading;
        private bool reloadPending;
        private bool rebuildingSuppliers;

        public UcFnBConcession()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal UcFnBConcession(InternalManagerApiClient api) : this()
        {
            this.api = api;
            btnAddImport.Enabled = true;
            Load += async (_, _) => await LoadAsync(silent: false);
            autoRefresh.Tick += async (_, _) => await SessionHandler.InBackgroundAsync(() => LoadAsync(silent: true));
            autoRefresh.Start();
        }

        private ManagerProductRow? Selected => gridMenu.CurrentRow?.Tag as ManagerProductRow;

        private string? SelectedSupplier => cboSupplier.SelectedIndex > 0 ? cboSupplier.SelectedItem?.ToString() : null;

        private void SetupRuntime()
        {
            UiTheme.StyleGrid(gridMenu);
            UiTheme.StyleGrid(gridHist);
            gridMenu.AllowUserToAddRows = gridHist.AllowUserToAddRows = false;
            gridMenu.MultiSelect = false;
            gridMenu.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            colMSupplier.HeaderText = "NCC Gần Nhất";
            colMPromo.HeaderText = "Giảm KM";
            colMPos.HeaderText = "Giá Bán";
            colHSupplier.HeaderText = "Nhà Cung Cấp / Lý Do";
            tabHist.Text = "Lịch Sử Kho";
            colMEdit.Text = "Sửa món";
            colMEdit.UseColumnTextForButtonValue = true;
            gridMenu.Columns.Insert(colMEdit.Index, colMAtPos);
            gridMenu.Columns.Insert(colMEdit.Index, colMOnline);
            gridMenu.Columns.Add(colMAdjust);
            gridHist.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ghi chú", ReadOnly = true, FillWeight = 140 });
            colMSupplier.FillWeight = 95;
            btnAddImport.Enabled = false;

            cboSupplier.Items.Add(AllSuppliers);
            cboSupplier.SelectedIndex = 0;
            cboSupplier.Width = 220;

            // Bộ lọc nằm cùng hàng với "Nhà cung cấp": nhóm món, trạng thái bán, tìm kiếm.
            cboCategory.Location = new Point(cboSupplier.Right + 10, cboSupplier.Top);
            cboSaleState.Location = new Point(cboCategory.Right + 8, cboSupplier.Top);
            txtSearch.Location = new Point(cboSaleState.Right + 8, cboSupplier.Top);
            Controls.AddRange(new Control[] { cboCategory, cboSaleState, txtSearch });
            cboCategory.SelectedIndexChanged += (_, _) => RenderMenu();
            cboSaleState.SelectedIndexChanged += (_, _) => RenderMenu();
            txtSearch.TextChanged += (_, _) =>
            {
                RenderMenu();
                RenderReceipts();
            };
            cboSupplier.SelectedIndexChanged += (_, _) =>
            {
                if (!rebuildingSuppliers)
                    RenderMenu();
            };

            btnAddImport.Click += async (_, _) => await ImportAsync();
            gridMenu.CellContentClick += async (_, e) =>
            {
                if (e.RowIndex < 0 || gridMenu.Rows[e.RowIndex].Tag is not ManagerProductRow product)
                    return;
                if (e.ColumnIndex == colMEdit.Index)
                    await EditAsync(product);
                else if (e.ColumnIndex == colMAtPos.Index)
                    await ToggleSaleAsync(product, new ManagerProductSaleInput(!product.SellsAtPos, product.SellsOnline), "tại quầy");
                else if (e.ColumnIndex == colMOnline.Index)
                    await ToggleSaleAsync(product, new ManagerProductSaleInput(product.SellsAtPos, !product.SellsOnline), "trên web");
                else if (e.ColumnIndex == colMAdjust.Index)
                    await AdjustAsync(product);
            };
            gridMenu.CellFormatting += FormatMenuCell;

            Disposed += (_, _) =>
            {
                autoRefresh.Dispose();
                lifetime.Cancel();
                lifetime.Dispose();
            };
        }

        /// <summary>
        /// Tải danh mục, nhà cung cấp và lịch sử nhập. Lần làm mới tự động (silent) không bật hộp thoại lỗi
        /// để không làm phiền khi máy chủ tạm mất kết nối; lần sau sẽ thử lại.
        /// </summary>
        private async Task LoadAsync(bool silent)
        {
            if (api is null || IsDisposed)
                return;
            if (loading)
            {
                // Đang tải dở (thường là lần tự làm mới): tải lại ngay sau đó để thấy thay đổi vừa lưu.
                reloadPending = true;
                return;
            }

            loading = true;
            try
            {
                if (silent)
                {
                    try
                    {
                        await FetchAndRenderAsync(api);
                    }
                    catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException
                                                   or JsonException or OperationCanceledException)
                    {
                    }
                }
                else
                {
                    await ManagerUi.RunAsync(this, () => FetchAndRenderAsync(api), "Chưa tải được danh mục bắp nước.");
                }
            }
            finally
            {
                loading = false;
            }

            if (reloadPending)
            {
                reloadPending = false;
                await LoadAsync(silent);
            }
        }

        private async Task FetchAndRenderAsync(InternalManagerApiClient client)
        {
            var productsTask = client.GetProductsAsync(null, lifetime.Token);
            var suppliersTask = client.GetSuppliersAsync(lifetime.Token);
            var receiptsTask = client.GetReceiptsAsync(ReceiptHistorySize, lifetime.Token);
            await Task.WhenAll(productsTask, suppliersTask, receiptsTask);
            if (IsDisposed)
                return;

            products = productsTask.Result;
            RenderSuppliers(suppliersTask.Result);
            RenderMenu();
            receipts = receiptsTask.Result;
            RenderReceipts();
        }

        private void RenderSuppliers(string[] suppliers)
        {
            string? current = SelectedSupplier;
            rebuildingSuppliers = true;
            try
            {
                cboSupplier.BeginUpdate();
                cboSupplier.Items.Clear();
                cboSupplier.Items.Add(AllSuppliers);
                cboSupplier.Items.AddRange(suppliers.Cast<object>().ToArray());
                cboSupplier.SelectedItem = current is not null && cboSupplier.Items.Contains(current) ? current : AllSuppliers;
            }
            finally
            {
                cboSupplier.EndUpdate();
                rebuildingSuppliers = false;
            }
        }

        /// <summary>Vẽ lại danh mục, giữ nguyên dòng đang chọn và vị trí cuộn (quan trọng khi tự làm mới).</summary>
        private void RenderMenu()
        {
            int? selectedId = Selected?.Id;
            int scrollRow = Math.Max(0, gridMenu.FirstDisplayedScrollingRowIndex);

            gridMenu.SuspendLayout();
            gridMenu.Rows.Clear();
            foreach (var product in products.Where(MatchesFilter))
            {
                string name = IsOnSale(product) ? product.Name : product.Name + " (ngừng bán)";
                int index = gridMenu.Rows.Add(product.Code, name, product.LastSupplier ?? "—",
                    ManagerProductCategory.Display(product.Category), ManagerUi.Money(product.ListPrice),
                    ManagerUi.Money(product.Discount), ManagerUi.Money(product.PosPrice), ManagerUi.Number(product.Stock));
                var row = gridMenu.Rows[index];
                row.Tag = product;
                row.Cells[colMAtPos.Index].Value = SaleText(product.SellsAtPos);
                row.Cells[colMOnline.Index].Value = SaleText(product.SellsOnline);
                if (product.Id == selectedId)
                    gridMenu.CurrentCell = row.Cells[0];
            }

            if (scrollRow > 0 && gridMenu.Rows.Count > 0)
                gridMenu.FirstDisplayedScrollingRowIndex = Math.Min(scrollRow, gridMenu.Rows.Count - 1);
            gridMenu.ResumeLayout();

            string shown = gridMenu.Rows.Count == products.Length ? $"{products.Length} món" : $"{gridMenu.Rows.Count}/{products.Length} món";
            lblSubtitle.Text = $"{shown} · {products.Count(product => product.SellsAtPos)} món bán tại quầy, {products.Count(product => product.SellsOnline)} món bán trên web · cập nhật lúc {DateTime.Now:HH:mm}";
            lblSubtitle.AutoSize = true;
        }

        private void RenderReceipts()
        {
            string search = SearchText;
            gridHist.SuspendLayout();
            gridHist.Rows.Clear();
            foreach (var receipt in receipts.Where(item => search.Length == 0 ||
                         Contains(item.Code, search) || Contains(item.Product, search) || Contains(item.Supplier, search) ||
                         Contains(item.Note, search)))
            {
                int row = gridHist.Rows.Add(receipt.Code, receipt.Time.ToString("dd/MM/yyyy HH:mm"), receipt.Supplier,
                    receipt.Product, (receipt.UnitCost is null && receipt.Quantity > 0 ? "+" : string.Empty) + ManagerUi.Number(receipt.Quantity),
                    ManagerUi.Money(receipt.Total), receipt.CreatedBy, receipt.Note ?? string.Empty);
                gridHist.Rows[row].Cells[^1].ToolTipText = receipt.Note ?? string.Empty;
            }
            gridHist.ResumeLayout();
        }

        private void FormatMenuCell(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || gridMenu.Rows[e.RowIndex].Tag is not ManagerProductRow product || e.CellStyle is not { } style)
                return;
            if (!IsOnSale(product))
                style.ForeColor = UiTheme.TextMuted;
            if (e.ColumnIndex == colMStock.Index && product.Stock <= LowStockThreshold)
                style.ForeColor = UiTheme.Danger;
            if (e.ColumnIndex == colMAtPos.Index)
                style.ForeColor = product.SellsAtPos ? UiTheme.Success : UiTheme.Danger;
            if (e.ColumnIndex == colMOnline.Index)
                style.ForeColor = product.SellsOnline ? UiTheme.Success : UiTheme.Danger;
        }

        private async Task ImportAsync()
        {
            if (api is null)
                return;
            using var modal = new ImportFnBModal(api, products, SelectedSupplier);
            if (modal.ShowDialog(FindForm()) != DialogResult.OK)
                return;
            tabs.SelectedTab = tabHist;
            await LoadAsync(silent: false);
        }

        /// <summary>Mở bán hoặc ngừng bán món ở một nơi, giữ nguyên giá và nơi còn lại. Món chưa có giá thì mở ô nhập giá.</summary>
        private async Task ToggleSaleAsync(ManagerProductRow product, ManagerProductSaleInput sale, string place)
        {
            if (api is null)
                return;
            bool opening = (sale.AtPos && !product.SellsAtPos) || (sale.Online && !product.SellsOnline);
            if (opening && product.ListPrice == 0)
            {
                await EditAsync(product, sale);
                return;
            }
            string other = place == "tại quầy" ? "Trên web" : "Tại quầy";
            bool otherSells = place == "tại quầy" ? product.SellsOnline : product.SellsAtPos;
            string question = opening ? $"Mở bán \"{product.Name}\" {place} với giá {ManagerUi.Money(product.PosPrice)}?"
                : $"Ngừng bán \"{product.Name}\" {place}? {other} {(otherSells ? "vẫn bán bình thường" : "cũng đang ngừng bán")}.";
            if (MessageBox.Show(FindForm(), question, "Trạng thái món", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (await ManagerUi.RunAsync(this, () => api.SetProductSaleAsync(product.Id, sale, lifetime.Token)))
                await LoadAsync(silent: false);
        }

        private async Task EditAsync(ManagerProductRow product, ManagerProductSaleInput? sale = null)
        {
            if (api is null)
                return;
            using var modal = new EditFnBPriceModal(api, product, sale);
            if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                await LoadAsync(silent: false);
        }

        private async Task AdjustAsync(ManagerProductRow product)
        {
            if (api is null)
                return;
            using var modal = new AdjustStockModal(api, product);
            if (modal.ShowDialog(FindForm()) == DialogResult.OK || modal.StockChanged)
                await LoadAsync(silent: false);
        }

        private static DataGridViewButtonColumn SaleColumn(string name, string header) => new()
        {
            Name = name, HeaderText = header, FlatStyle = FlatStyle.Flat, FillWeight = 65,
            ToolTipText = $"Bấm để mở bán hoặc ngừng bán {header.ToLowerInvariant()}"
        };

        private static string SaleText(bool sells) => sells ? "● Bán" : "○ Ngừng";

        private string SearchText => txtSearch.Text.Trim();

        private bool MatchesFilter(ManagerProductRow product)
        {
            string? supplier = SelectedSupplier;
            string? category = cboCategory.SelectedIndex > 0 ? ManagerProductCategory.All[cboCategory.SelectedIndex - 1] : null;
            string search = SearchText;
            bool stateMatches = (SaleFilter)Math.Max(0, cboSaleState.SelectedIndex) switch
            {
                SaleFilter.AtPos => product.SellsAtPos,
                SaleFilter.Online => product.SellsOnline,
                SaleFilter.Stopped => !IsOnSale(product),
                SaleFilter.LowStock => product.Stock <= LowStockThreshold,
                _ => true
            };
            return stateMatches &&
                   (supplier is null || product.LastSupplier == supplier) &&
                   (category is null || product.Category == category) &&
                   (search.Length == 0 || Contains(product.Code, search) || Contains(product.Name, search));
        }

        private static bool Contains(string? value, string search) =>
            value?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true;

        private static bool IsOnSale(ManagerProductRow product) => product.SellsAtPos || product.SellsOnline;
    }
}
