using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Orders;

namespace Cinema.WinForms.Features.Refunds;

public partial class RefundRequestView : UserControl
{
    private readonly Button refresh = UiTheme.SecondaryButton("Tải lại");
    private readonly Button btnAiDraft = UiTheme.SecondaryButton("✨ AI Soạn lý do");
    private PosOrderDetail? detail;
    internal PosOrderDetail? ActiveOrder => detail;
    private bool canSubmit;
    private bool creating;

    public RefundRequestView()
    {
        InitializeComponent();
        cmbReason.SelectedIndex = -1;
        btnAiDraft.ForeColor = UiTheme.Primary;
        btnAiDraft.FlatAppearance.BorderColor = UiTheme.Primary;
        btnAiDraft.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        btnAiDraft.Height = 28;
        btnAiDraft.Dock = DockStyle.Top;
        btnAiDraft.Margin = new Padding(0, 0, 0, 4);
        btnAiDraft.Click += (_, _) =>
        {
            if (detail is { } order && creating)
            {
                AiDraftNoteRequested?.Invoke(new PosAiDraftNoteRequest(
                    "Refund",
                    txtNote.Text.Trim(),
                    order.Order.Code,
                    null,
                    cmbReason.SelectedItem as string));
            }
        };
        pnlNoteField.Controls.Add(btnAiDraft);

        refresh.Anchor = AnchorStyles.Right;
        refresh.Width = 103;
        layoutFooter.Controls.Add(refresh, 1, 0);
        refresh.Click += (_, _) =>
        {
            if (detail is { } order)
                RefreshRequested?.Invoke(order.Order.Id);
        };
        btnSubmit.Click += (_, _) => Submit();
        cmbReason.SelectedIndexChanged += (_, _) =>
        {
            if (creating && detail is { } order)
                ShowQuote(order);
        };
    }

    internal event Action<int>? BackRequested;
    internal event Action<int>? RefreshRequested;
    internal event Action<int, PosRefundInput>? RequestSubmitted;
    internal event Action<int, PosRefundPayout>? PayoutSubmitted;
    internal event Action<PosAiDraftNoteRequest>? AiDraftNoteRequested;

    internal void SetAiDraftBusy(bool isBusy)
    {
        btnAiDraft.Enabled = !isBusy && creating;
        btnAiDraft.Text = isBusy ? "✨ AI đang soạn…" : "✨ AI Soạn lý do";
    }

    internal void ApplyAiDraftedNote(string drafted)
    {
        if (!string.IsNullOrWhiteSpace(drafted) && creating)
        {
            txtNote.Text = drafted.Length > txtNote.MaxLength ? drafted[..txtNote.MaxLength] : drafted;
            txtNote.Focus();
            txtNote.SelectionStart = txtNote.TextLength;
        }
    }

    internal void ShowFor(PosOrderDetail order)
    {
        detail = order;
        var refund = order.Refund;
        creating = refund?.Status is null or PosRefundStatus.Rejected &&
            (order.Quote.Allowed || order.MistakeQuote?.Allowed == true);
        bool bank = IsBankPayout(order);
        canSubmit = creating || order.CanSettle;
        bool approved = refund?.Status == PosRefundStatus.Approved;
        bool rejected = refund?.Status == PosRefundStatus.Rejected;
        bool finished = refund?.Status == PosRefundStatus.Refunded;

        lblTitle.Text = "Hủy vé và hoàn tiền";
        lblOrderCode.Text = $"Hóa đơn {order.Order.Code}";
        lblShowtime.Text = $"{order.Order.Movie} · {order.Auditorium} · {order.ShowtimeStartsAt:HH:mm dd/MM/yyyy}";
        lblEligibilityTitle.Text = refund is null
            ? order.Quote.Allowed ? "Đủ điều kiện gửi yêu cầu" : "Chưa đủ điều kiện hoàn"
            : OrderDisplay.Status(order.Order.Status, refund.Status);
        lblEligibilityDetails.Text = refund?.Status switch
        {
            _ when refund?.NeedsPayoutReconciliation == true =>
                "Rạp đã hủy suất hoặc khóa ghế. Kiểm tra chứng từ của khoản đã duyệt trước khi chi. Nếu đã trả, chỉ ghi nhận chứng từ cũ.",
            PosRefundStatus.Pending => $"Đã gửi lúc {refund.RequestedAt:HH:mm dd/MM}. Chờ quản lý duyệt.",
            PosRefundStatus.Approved => order.SettlementBlock ?? $"Duyệt bởi {refund.Reviewer}. Ghi nhận sau khi đã hoàn tiền cho khách.",
            PosRefundStatus.Rejected => (refund.ReviewNote ?? "Quản lý đã từ chối.") +
                (order.Quote.Allowed ? " Có thể gửi yêu cầu mới." : $" {order.Quote.Detail}"),
            PosRefundStatus.Refunded => $"Đã thực chi lúc {refund.ProcessedAt:HH:mm dd/MM} · {refund.Processor}.",
            _ => order.Quote.Detail
        };
        pnlEligibility.BackColor = approved || finished || refund is null && order.Quote.Allowed
            ? Color.FromArgb(187, 247, 208) : Color.FromArgb(253, 230, 138);
        lblEligibleIcon.Text = canSubmit || finished ? "✓" : "!";
        lblItem1.Text = $"{order.Tickets.Count} vé";
        lblItemStatus1.Text = order.Tickets.Any(ticket => ticket.Cancelled) ? "Đã hủy" :
            order.Tickets.Any(ticket => ticket.CheckedIn) ? "Có vé đã qua cổng" : "Chưa qua cổng";
        lblItemAmount1.Text = OrderDisplay.Money(order.Tickets.Sum(ticket => ticket.Paid));
        lblItem2.Text = $"{order.Products.Sum(line => line.Quantity)} bắp nước";
        lblItemStatus2.Text = order.Products.Count == 0 ? "—" : finished ? "Đã hoàn" :
            order.Products.Any(product => product.Fulfilled) ? "Có món đã giao" : "Chưa giao";
        lblItemAmount2.Text = OrderDisplay.Money(order.Products.Sum(product => product.Total));

        decimal fee = creating ? order.Quote.Fee : refund?.Fee ?? order.Quote.Fee;
        decimal amount = creating ? order.Quote.Amount : refund?.Amount ?? order.Quote.Amount;
        lblRequestTitle.Text = refund?.PriorRefundId != null
            ? $"Đã ghi nhận trước đó {OrderDisplay.Money(refund.PriorPaidAmount)}"
            : $"Chi tiết hoàn · Phí {OrderDisplay.Money(fee)}";
        lblExpectedRefundCaption.Text = refund?.PriorRefundId != null ? "Khoản bổ sung" : finished ? "Đã hoàn" : "Khách nhận";
        lblExpectedRefund.Text = OrderDisplay.Money(amount);
        lblRefundMethod.Text = amount == 0 ? "Không có khoản thực chi" :
            OrderDisplay.Payment(order.Order.Payment) + (order.IsDemo ? " (thử)" : "");

        flowReasonCaption.Visible = pnlReasonField.Visible = creating;
        cmbReason.SelectedIndex = -1;
        lblNote.Visible = pnlNoteField.Visible = creating || refund is not null;
        lblNote.Text = creating ? "Ghi chú (tùy chọn)" : bank ? "Mã giao dịch hoàn tiền" : "Thông tin yêu cầu";
        txtNote.MaxLength = bank ? 100 : 400;
        txtNote.ReadOnly = !creating && !bank;
        txtNote.Text = creating || bank || refund is null ? string.Empty
            : string.Join(Environment.NewLine, new[] { refund.Reason, refund.Note, refund.BankReference }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
        txtNote.PlaceholderText = bank ? "Nhập mã giao dịch đã hoàn cho khách" : "Nhập vài từ mô tả ngắn rồi bấm ✨ AI Soạn lý do (tùy chọn)";
        btnAiDraft.Visible = creating;
        btnAiDraft.Enabled = creating;
        btnAiDraft.Text = "✨ AI Soạn lý do";
        btnSubmit.Text = refund?.NeedsPayoutReconciliation == true ? "Ghi nhận đối soát" : approved ? "Xác nhận đã hoàn" : "Gửi yêu cầu hủy";
        btnSubmit.Visible = creating || approved;
        if (creating)
            ShowQuote(order);
        SetBusy(false);
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    /// <summary>Quầy bán nhầm không tính phí và không theo hạn hoàn vé, nên phí và điều kiện đổi theo lý do đang chọn.</summary>
    private PosRefundQuote QuoteFor(PosOrderDetail order) =>
        PosCounterMistake.IsReason(cmbReason.SelectedItem as string) && order.MistakeQuote is { Allowed: true } mistake
            ? mistake : order.Quote;

    private void ShowQuote(PosOrderDetail order)
    {
        var quote = QuoteFor(order);
        bool picked = cmbReason.SelectedIndex >= 0;
        string mistakeHint = order.MistakeQuote is { Allowed: true } mistake
            ? $"Quầy bán nhầm: không tính phí nếu gửi trước {mistake.RequestUntil:HH:mm}." : string.Empty;
        bool mistakeOnly = !picked && !quote.Allowed;
        var shown = mistakeOnly ? order.MistakeQuote! : quote;
        lblEligibilityTitle.Text = mistakeOnly ? "Chỉ còn hoàn được nếu quầy bán nhầm"
            : quote.Allowed ? "Đủ điều kiện gửi yêu cầu" : "Chưa đủ điều kiện hoàn";
        lblEligibilityDetails.Text = mistakeOnly ? mistakeHint
            : quote == order.MistakeQuote ? mistakeHint
            : picked || mistakeHint.Length == 0 ? quote.Detail : $"{quote.Detail} {mistakeHint}";
        if (order.Refund is { Status: PosRefundStatus.Rejected } rejected && !picked)
            lblEligibilityDetails.Text = $"Đã từ chối: {rejected.ReviewNote} {lblEligibilityDetails.Text}";
        pnlEligibility.BackColor = quote.Allowed ? Color.FromArgb(187, 247, 208) : Color.FromArgb(253, 230, 138);
        lblEligibleIcon.Text = quote.Allowed ? "✓" : "!";
        lblRequestTitle.Text = $"Chi tiết hoàn · Phí {OrderDisplay.Money(shown.Fee)}";
        lblExpectedRefund.Text = OrderDisplay.Money(shown.Amount);
        lblRefundMethod.Text = shown.Amount == 0 ? "Không có khoản thực chi" :
            OrderDisplay.Payment(order.Order.Payment) + (order.IsDemo ? " (thử)" : "");
    }

    internal void SetBusy(bool busy)
    {
        btnSubmit.Enabled = !busy && canSubmit;
        cmbReason.Enabled = !busy;
        txtNote.Enabled = !busy;
        refresh.Enabled = btnBack.Enabled = !busy;
    }

    private void Submit()
    {
        if (detail is not { } order || !canSubmit)
            return;
        if (order.Refund is { Status: PosRefundStatus.Approved } approved)
        {
            bool bank = IsBankPayout(order);
            string? reference = bank ? txtNote.Text.Trim() : null;
            if (bank && string.IsNullOrEmpty(reference))
            {
                txtNote.Focus();
                MessageBox.Show(this, "Nhập mã giao dịch hoàn tiền.", "Hoàn tiền");
                return;
            }
            string question = approved.Amount == 0 ? "Xác nhận hủy vé? Hóa đơn này không có khoản thực chi."
                : order.IsDemo ? $"Xác nhận hoàn thử {OrderDisplay.Money(approved.Amount)} và hủy vé?"
                : $"Bạn đã hoàn {OrderDisplay.Money(approved.Amount)} cho khách bằng {OrderDisplay.Payment(approved.Payment)}?";
            if (approved.NeedsPayoutReconciliation)
                question = $"Bạn đã đối chiếu và xác nhận khách đã nhận {OrderDisplay.Money(approved.Amount)} theo yêu cầu {approved.Code}?";
            if (Confirm(question))
                PayoutSubmitted?.Invoke(order.Order.Id, new(approved.Id, reference, approved.NeedsPayoutReconciliation));
            return;
        }

        if (cmbReason.SelectedItem is not string reason || reason == "Khác" && string.IsNullOrWhiteSpace(txtNote.Text))
        {
            MessageBox.Show(this, "Chọn lý do hủy vé. Với lý do Khác, hãy ghi rõ trong phần ghi chú.", "Hủy vé");
            return;
        }
        var quote = QuoteFor(order);
        if (!quote.Allowed)
        {
            MessageBox.Show(this, quote.Detail, "Hủy vé");
            return;
        }
        if (Confirm("Gửi yêu cầu hoàn toàn bộ hóa đơn cho quản lý duyệt?"))
            RequestSubmitted?.Invoke(order.Order.Id, new(reason, txtNote.Text, quote.Fee));
    }

    private bool Confirm(string question) => MessageBox.Show(this, question, "Hủy vé và hoàn tiền",
        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private static bool IsBankPayout(PosOrderDetail order) => order.CanSettle &&
        order.Refund is { Amount: > 0, Payment: "VietQR" or "VNPAY" };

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
        Size minimumSize = LogicalToDeviceUnits(new Size(824, 549));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void BtnBack_Click(object? sender, EventArgs e)
    {
        if (detail is { } order)
            BackRequested?.Invoke(order.Order.Id);
    }
}
