using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Orders;

public partial class OrderListView : UserControl
{
    private readonly DataGridView grid = UiTheme.Grid();
    private readonly DataGridViewButtonColumn colDetails = new()
        { HeaderText = "Chi tiết", Text = "Xem", UseColumnTextForButtonValue = true, FillWeight = 55 };
    private readonly Button payouts = UiTheme.SecondaryButton("Chờ chi tiền");
    private readonly Button vnpay = UiTheme.SecondaryButton("Tra VNPAY");
    private bool awaitingPayout;
    private int page = 1;
    private int pageCount = 1;
    private int total;
    private DateOnly? transactionDate;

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
        grid.Columns["movie"]!.FillWeight = 135;
        grid.Columns.Add(colDetails);
        pnlOrders.Controls.Add(grid);
        grid.CellContentClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == grid.Columns.Count - 1 && grid.Rows[e.RowIndex].Tag is int id)
                (awaitingPayout ? PayoutRequested : DetailsRequested)?.Invoke(id);
        };
        payouts.Dock = vnpay.Dock = DockStyle.Fill;
        payouts.Margin = vnpay.Margin = new Padding(9, 0, 0, 0);
        var shortcuts = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0), ColumnCount = 2, RowCount = 1 };
        shortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        shortcuts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        shortcuts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shortcuts.Controls.Add(payouts, 0, 0);
        shortcuts.Controls.Add(vnpay, 1, 0);
        vnpay.Click += (_, _) => VnpayLookupRequested?.Invoke(txtSearch.Text.Trim());
        payouts.Click += (_, _) => ShowAwaitingPayout(!awaitingPayout);
        layoutSearchBar.Controls.Add(shortcuts, 2, 0);

        txtSearch.PlaceholderText = "Quét mã QR, hoặc nhập mã hóa đơn, mã vé, tên/SĐT";
        cmbStatusFilter.Items.Clear();
        cmbStatusFilter.Items.AddRange(["Mọi trạng thái", "Đã thanh toán", "Đã hoàn tiền"]);
        cmbPaymentFilter.SelectedIndex = cmbStatusFilter.SelectedIndex = 0;
        SetDateFilter(null);
        lblDateFilter.Click += (_, _) => SetDateFilter(null);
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
                // Lần quét kế tiếp ghi đè mã cũ, không nối vào sau.
                txtSearch.SelectAll();
            }
        };
        cmbPaymentFilter.SelectedIndexChanged += (_, _) => ChangePage(1);
        cmbStatusFilter.SelectedIndexChanged += (_, _) => ChangePage(1);
        dtpTransactionDate.ValueChanged += (_, _) => SetDateFilter(DateOnly.FromDateTime(dtpTransactionDate.Value));
        dtpTransactionDate.CloseUp += (_, _) => SetDateFilter(DateOnly.FromDateTime(dtpTransactionDate.Value));
        btnPreviousPage.Click += (_, _) => ChangePage(page - 1);
        btnNextPage.Click += (_, _) => ChangePage(page + 1);
    }

    /// <summary>Chỉ hiện các khoản đã duyệt đang chờ Nhân viên chi. Bộ lọc khác tạm tắt để không che mất khoản nào.</summary>
    private void ShowAwaitingPayout(bool show)
    {
        awaitingPayout = show;
        layoutFilters.Enabled = !show;
        txtSearch.Clear();
        lblTitle.Text = show ? "Các khoản chờ chi tiền" : "Danh sách & tra cứu hóa đơn";
        grid.Columns["amount"]!.HeaderText = show ? "Cần chi" : "Tổng tiền";
        colDetails.Text = show ? "Chi tiền" : "Xem";
        ChangePage(1);
    }

    private void SetDateFilter(DateOnly? date)
    {
        bool changed = transactionDate != date;
        transactionDate = date;
        dtpTransactionDate.CustomFormat = date.HasValue ? "dd/MM/yyyy" : "'Tất cả ngày'";
        lblDateFilter.Text = date.HasValue ? "Xóa lọc ngày" : "Lọc ngày";
        lblDateFilter.Cursor = date.HasValue ? Cursors.Hand : Cursors.Default;
        lblDateFilter.ForeColor = date.HasValue ? Color.RoyalBlue : ForeColor;
        if (changed)
            ChangePage(1);
    }

    internal event Action<int>? DetailsRequested;
    internal event Action<int>? PayoutRequested;
    /// <summary>Kèm nội dung đang gõ ở ô tìm để khỏi phải gõ lại.</summary>
    internal event Action<string>? VnpayLookupRequested;
    internal event Action? SearchRequested;

    internal PosOrderQuery Query => awaitingPayout
        ? new(txtSearch.Text.Trim(), Status: PosRefundStatus.Approved, Page: page)
        : new(txtSearch.Text.Trim(),
        transactionDate,
        cmbPaymentFilter.SelectedIndex switch { 1 => "Cash", 2 => "VNPAY", _ => null },
        cmbStatusFilter.SelectedIndex switch { 1 => "Paid", 2 => "Refunded", _ => null }, page);

    internal void ShowOrders(PosOrderPage result)
    {
        page = result.Page;
        pageCount = result.PageCount;
        total = result.Total;
        payouts.Text = awaitingPayout ? "‹ Tất cả hóa đơn" : $"Chờ chi tiền ({result.AwaitingPayout:N0})";
        payouts.BackColor = !awaitingPayout && result.AwaitingPayout > 0 ? Color.FromArgb(254, 243, 199) : Color.White;
        grid.Rows.Clear();
        foreach (var order in result.Orders)
        {
            int index = grid.Rows.Add(order.Code, order.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                order.Customer ?? "Khách lẻ", Content(order),
                OrderDisplay.Money(awaitingPayout ? order.PayoutDue : order.Total), OrderDisplay.Payment(order.Payment), OrderDisplay.Status(order.Status, order.RefundStatus));
            grid.Rows[index].Tag = order.Id;
        }
        SetLoading(false);
    }

    private static string Content(PosOrderRow order) =>
        order.AddOnToCode is not null ? "Bắp nước mua thêm"
        : order.TicketCount == 0 ? "Bắp nước" : $"{order.Movie} · {order.TicketCount} vé";

    internal void SetLoading(bool busy, string? error = null)
    {
        if (busy || error is not null)
            grid.Rows.Clear();
        lblInvoiceCount.Text = error ?? (busy ? "Đang tải hóa đơn…" : awaitingPayout ? $"{total:N0} khoản chờ chi" : $"{total:N0} hóa đơn");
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
