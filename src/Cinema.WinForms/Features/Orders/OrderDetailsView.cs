using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Reporting;

namespace Cinema.WinForms.Features.Orders;

public partial class OrderDetailsView : UserControl
{
    private readonly DataGridView tickets = UiTheme.Grid();
    private readonly DataGridView products = UiTheme.Grid();
    private readonly Button delivered = UiTheme.SecondaryButton("Đã giao bắp nước");
    private PosOrderDetail? currentOrder;
    internal PosOrderDetail? ActiveOrder => currentOrder;

    public OrderDetailsView()
    {
        InitializeComponent();
        layoutTicketGrid.Hide();
        layoutConcessionGrid.Hide();
        tickets.Dock = products.Dock = DockStyle.Fill;
        tickets.Columns.Add("code", "Mã vé");
        tickets.Columns.Add("seat", "Ghế");
        tickets.Columns.Add("type", "Loại ghế");
        tickets.Columns.Add("price", "Thực trả");
        tickets.Columns.Add("status", "Trạng thái");
        products.Columns.Add("name", "Mặt hàng");
        products.Columns.Add("quantity", "Số lượng");
        products.Columns.Add("total", "Thành tiền");
        products.Columns.Add("status", "Trạng thái");
        pnlTicketGrid.Controls.Add(tickets);
        pnlConcessionGrid.Controls.Add(products);
        layoutConcessions.RowStyles[1].Height = 116F;
        layoutFooter.ColumnStyles[0].Width = 110;
        layoutFooter.ColumnStyles[1].Width = 130;
        layoutFooter.ColumnStyles[3].Width = 250;
        delivered.Dock = DockStyle.Fill;
        layoutFooter.Controls.Add(delivered, 2, 0);
        delivered.Click += (_, _) =>
        {
            if (currentOrder is { } order && MessageBox.Show(this,
                "Xác nhận khách đã nhận toàn bộ bắp nước trong hóa đơn?", "Giao bắp nước",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                DeliveredRequested?.Invoke(order.Order.Id);
        };
        btnPrintTickets.Click += (_, _) =>
        {
            if (currentOrder is { } order)
                SalePrintPreview.ShowTickets(this, order);
        };
        btnPrintInvoice.Click += (_, _) =>
        {
            if (currentOrder is { } order)
                SalePrintPreview.ShowInvoice(this, order);
        };
    }

    internal event EventHandler? BackRequested;
    internal event Action<int>? RefundRequested;
    internal event Action<int>? DeliveredRequested;

    internal void ShowFor(PosOrderDetail detail)
    {
        currentOrder = detail;
        var order = detail.Order;
        bool refunded = order.Status == PosRefundStatus.Refunded;
        bool pendingRefund = !refunded && order.RefundStatus == PosRefundStatus.Pending;
        lblTitle.Text = order.AddOnToCode is { } original ? $"Hóa đơn {order.Code} · mua thêm cho {original}" : $"Hóa đơn {order.Code}";
        lblStatus.Text = OrderDisplay.Status(order.Status, order.RefundStatus);
        lblStatus.BackColor = refunded ? Color.FromArgb(254, 226, 226)
            : pendingRefund ? Color.FromArgb(254, 243, 199)
            : Color.FromArgb(220, 252, 231);
        lblStatus.ForeColor = refunded ? Color.FromArgb(185, 28, 28)
            : pendingRefund ? Color.FromArgb(146, 64, 14)
            : Color.FromArgb(22, 101, 52);

        tickets.Rows.Clear();
        foreach (var ticket in detail.Tickets)
            tickets.Rows.Add(ticket.Code, ticket.Seat, ticket.SeatType, OrderDisplay.Money(ticket.Paid), OrderDisplay.Ticket(ticket));
        products.Rows.Clear();
        foreach (var product in detail.Products)
            products.Rows.Add(product.Name, product.Quantity, OrderDisplay.Money(product.Total),
                refunded ? "Đã hoàn" : product.Fulfilled ? "Đã giao" : "Chưa giao");

        pnlTicketGrid.Visible = detail.Tickets.Count > 0;
        pnlConcessionGrid.Visible = detail.Products.Count > 0;
        lblTicketSummary.Visible = detail.Tickets.Count == 0;
        lblTicketSummary.Text = "Hóa đơn không có vé.";
        lblConcessionSummary.Visible = detail.Products.Count == 0;
        lblConcessionSummary.Text = "Hóa đơn không có bắp nước.";
        layoutShowtimeNote.Visible = detail.ShowtimeStartsAt is not null || detail.Refund is not null;
        lblShowtimeNote.Text = $"{order.Movie} · {detail.Auditorium} · {detail.ShowtimeStartsAt:dd/MM/yyyy HH:mm}";
        lblTimeRemaining.Text = detail.Refund?.Status switch
        {
            PosRefundStatus.Refunded => $"Đã hoàn {OrderDisplay.Money(detail.Refund.Amount + detail.Refund.PriorPaidAmount)}",
            PosRefundStatus.Approved => "Đã duyệt, chờ ghi nhận hoàn tiền",
            _ => detail.Quote.RequestUntil is { } deadline && detail.Quote.Allowed
                ? $"Hạn gửi yêu cầu hoàn {deadline:HH:mm dd/MM}" : string.Empty
        };
        bool isWebOrder = order.Code.StartsWith("WEB-", StringComparison.OrdinalIgnoreCase)
            || (order.Customer is not null && string.Equals(detail.Cashier, order.Customer, StringComparison.OrdinalIgnoreCase));
        lblStaffValue.Text = isWebOrder ? "Đặt trực tuyến (Web)" : detail.Cashier;
        lblTerminalValue.Text = detail.Terminal ?? "—";
        lblCreatedValue.Text = (detail.PaidAt ?? order.CreatedAt).ToString("dd/MM/yyyy HH:mm");
        lblCustomerValue.Text = detail.Phone is null ? order.Customer ?? "Khách lẻ" : $"{order.Customer}\n{detail.Phone}";
        lblCustomerCaption.Text = order.Customer is null ? "Khách hàng" : "Thành viên";

        lblSubtotalValue.Text = OrderDisplay.Money(detail.Subtotal);
        lblDiscountValue.Text = OrderDisplay.Money(detail.Discount);
        lblTotalCaption.Text = "Tổng đã thanh toán";
        lblTotalValue.Text = OrderDisplay.Money(order.Total);
        lblMethodValue.Text = OrderDisplay.Payment(order.Payment) + (detail.IsDemo ? " (thử)" : "");
        lblTenderedValue.Text = OrderDisplay.Money(detail.Received);
        lblChangeValue.Text = OrderDisplay.Money(detail.Change);
        btnPrintTickets.Enabled = !refunded && detail.Tickets.Any(ticket => !ticket.Cancelled && !ticket.CheckedIn);
        btnPrintInvoice.Enabled = true;
        btnRefund.Enabled = true;
        btnRefund.Text = detail.Refund is null ? "Hủy vé / Hoàn tiền" : "Xem yêu cầu hoàn tiền";
        btnRefund.BackColor = UiTheme.Primary;
        delivered.Visible = !refunded && detail.Products.Any(product => !product.Fulfilled);
        delivered.Enabled = detail.CanDeliver;
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    internal void SetBusy(bool busy)
    {
        btnRefund.Enabled = !busy;
        delivered.Enabled = !busy && currentOrder?.CanDeliver == true;
        lnkBack.Enabled = !busy;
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
        Size minimumSize = LogicalToDeviceUnits(new Size(848, 660));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void LnkBack_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e) =>
        BackRequested?.Invoke(this, EventArgs.Empty);

    private void BtnRefund_Click(object? sender, EventArgs e)
    {
        if (currentOrder is { } order)
            RefundRequested?.Invoke(order.Order.Id);
    }
}
