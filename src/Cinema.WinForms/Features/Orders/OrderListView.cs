using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Orders;

public partial class OrderListView : UserControl
{
    private readonly DataGridView grid = UiTheme.Grid();
    private int page = 1;
    private int pageCount = 1;
    private int total;

    public OrderListView()
    {
        InitializeComponent();
        layoutOrders.Hide();
        grid.Dock = DockStyle.Fill;
        grid.Columns.Add("code", "Mã hóa đơn");
        grid.Columns.Add("date", "Thời gian");
        grid.Columns.Add("customer", "Khách hàng");
        grid.Columns.Add("movie", "Nội dung");
        grid.Columns.Add("amount", "Tổng tiền");
        grid.Columns.Add("method", "Thanh toán");
        grid.Columns.Add("status", "Trạng thái");
        grid.Columns.Add(new DataGridViewButtonColumn { HeaderText = "Chi tiết", Text = "Xem", UseColumnTextForButtonValue = true, FillWeight = 55 });
        pnlOrders.Controls.Add(grid);
        grid.CellContentClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == grid.Columns.Count - 1 && grid.Rows[e.RowIndex].Tag is int id)
                DetailsRequested?.Invoke(id);
        };

        txtSearch.PlaceholderText = "Mã hóa đơn, vé, QR hoặc tên/SĐT thành viên";
        cmbPaymentFilter.Items.Clear();
        cmbPaymentFilter.Items.AddRange(["Mọi phương thức", "Tiền mặt", "VietQR", "VNPAY"]);
        cmbStatusFilter.Items.Clear();
        cmbStatusFilter.Items.AddRange(["Mọi trạng thái", "Đã thanh toán", "Đã hoàn tiền"]);
        cmbPaymentFilter.SelectedIndex = cmbStatusFilter.SelectedIndex = 0;
        dtpTransactionDate.ShowCheckBox = true;
        dtpTransactionDate.Checked = false;
        lblDateFilter.Text = "Lọc ngày";
        btnPage2.Hide();
        btnPage7.Hide();
        lblPageGap.Hide();
        btnPage1.Enabled = false;
        btnSearch.Click += (_, _) => ChangePage(1);
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ChangePage(1);
            }
        };
        cmbPaymentFilter.SelectedIndexChanged += (_, _) => ChangePage(1);
        cmbStatusFilter.SelectedIndexChanged += (_, _) => ChangePage(1);
        dtpTransactionDate.ValueChanged += (_, _) => ChangePage(1);
        btnPreviousPage.Click += (_, _) => ChangePage(page - 1);
        btnNextPage.Click += (_, _) => ChangePage(page + 1);
    }

    internal event Action<int>? DetailsRequested;
    internal event Action? SearchRequested;

    internal PosOrderQuery Query => new(txtSearch.Text.Trim(),
        dtpTransactionDate.Checked ? DateOnly.FromDateTime(dtpTransactionDate.Value) : null,
        cmbPaymentFilter.SelectedIndex switch { 1 => "Cash", 2 => "VietQR", 3 => "VNPAY", _ => null },
        cmbStatusFilter.SelectedIndex switch { 1 => "Paid", 2 => "Refunded", _ => null }, page);

    internal void ShowOrders(PosOrderPage result)
    {
        page = result.Page;
        pageCount = result.PageCount;
        total = result.Total;
        grid.Rows.Clear();
        foreach (var order in result.Orders)
        {
            int index = grid.Rows.Add(order.Code, order.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                order.Customer ?? "Khách lẻ", $"{order.Movie ?? "Bắp nước"} · {order.TicketCount} vé",
                OrderDisplay.Money(order.Total), OrderDisplay.Payment(order.Payment), OrderDisplay.Status(order.Status, order.RefundStatus));
            grid.Rows[index].Tag = order.Id;
        }
        SetLoading(false);
    }

    internal void SetLoading(bool busy, string? error = null)
    {
        if (busy || error is not null)
            grid.Rows.Clear();
        lblInvoiceCount.Text = error ?? (busy ? "Đang tải hóa đơn…" : $"{total:N0} hóa đơn");
        btnPage1.Text = $"{page}/{pageCount}";
        btnPreviousPage.Enabled = !busy && error is null && page > 1;
        btnNextPage.Enabled = !busy && error is null && page < pageCount;
    }

    private void ChangePage(int requestedPage)
    {
        page = Math.Max(1, requestedPage);
        SearchRequested?.Invoke();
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
        Size minimumSize = LogicalToDeviceUnits(new Size(836, 488));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }
}
