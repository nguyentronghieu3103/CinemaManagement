using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

internal sealed partial class VnpayReconciliationView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly bool legacy;
    private object? editing;

    internal VnpayReconciliationView(InternalAdminApiClient api, bool legacy = false)
    {
        InitializeComponent();
        this.api = api;
        this.legacy = legacy;
        AdminUi.DrawBorders(card);
        reference.MaxLength = PaymentReviewRules.MaxReferenceLength;
        note.MaxLength = PaymentReviewRules.MaxNoteLength;
        // Design hiện bản "Đối soát VNPAY"; màn hình đơn Web cũ dùng chung bố cục, chỉ đổi chữ và ẩn bớt cột.
        if (legacy)
        {
            PageTitle = "Đối soát đơn Web cũ";
            colBank.HeaderText = "Mã Web cũ";
            reference.PlaceholderText = "Mã giao dịch đối soát";
            positive.Text = "Xác nhận đã thu";
        }
        colCustomer.Visible = colPhone.Visible = colShowtime.Visible = !legacy;

        reload.Click += async (_, _) => await LoadDataAsync();
        positive.Click += async (_, _) => await ResolveAsync(true);
        unpaid.Click += async (_, _) => await ResolveAsync(false);
        void UpdateSelection()
        {
            object? selected = grid.SelectedRows.Count == 1 ? grid.SelectedRows[0].Tag : null;
            reference.Enabled = note.Enabled = positive.Enabled = unpaid.Enabled = selected is not null;
            if (selected is null || selected.Equals(editing))
                return;
            // Mã và ghi chú đã gõ là của đơn trước, không được mang sang đơn khác.
            editing = selected;
            reference.Clear();
            note.Clear();
        }
        grid.SelectionChanged += (_, _) => UpdateSelection();
        UpdateSelection();
    }

    protected override async Task LoadDataAsync()
    {
        if (legacy)
        {
            LegacyWebPaymentReview[] legacyRows = [];
            if (!await RunAsync(async () => legacyRows = await api.GetLegacyWebPaymentsAsync(CancellationToken.None)))
                return;
            grid.Rows.Clear();
            foreach (var item in legacyRows)
            {
                int index = grid.Rows.Add("Web", item.OrderCode, "", "", "", item.Amount.ToString("N0"),
                    "Chờ chứng từ", item.RecordedReference ?? "—");
                grid.Rows[index].Tag = item;
            }
            grid.ClearSelection();
            return;
        }
        VnpayReviewItem[]? rows = null;
        if (!await RunAsync(async () => rows = await api.GetVnpayReviewsAsync(CancellationToken.None)) || rows is null)
            return;

        grid.Rows.Clear();
        foreach (var item in rows)
        {
            int index = grid.Rows.Add(item.Channel, item.OrderCode,
                item.Customer ?? (item.Channel == "POS" ? "Khách tại quầy" : "—"), item.Phone ?? "—", item.Showtime ?? "—",
                item.Amount.ToString("N0"), item.State == "Review" ? "Cần đối soát" : "Hết hạn chờ", item.GatewayReference ?? "—");
            grid.Rows[index].Tag = item;
            if (item.State == "Review")
                grid.Rows[index].Cells[colState.Index].Style.ForeColor = UiTheme.Danger;
        }
        grid.ClearSelection();
    }

    private async Task ResolveAsync(bool positive)
    {
        if (grid.SelectedRows.Count != 1)
            return;
        var selected = grid.SelectedRows[0].Tag;
        string code = reference.Text.Trim();
        string? codeError = legacy ? PaymentReviewRules.LegacyReferenceError(code) : PaymentReviewRules.ReferenceError(positive, code);
        if ((codeError ?? PaymentReviewRules.NoteError(note.Text.Trim())) is { } error)
        {
            MessageBox.Show(this, error, "Đối soát", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            (codeError is null ? note : reference).Focus();
            return;
        }
        bool resolved = false;
        if (selected is LegacyWebPaymentReview old)
        {
            string action = positive ? "đã thu tiền theo chứng từ" : "chưa thu tiền, hủy vé chưa sử dụng";
            if (Confirm(old.OrderCode, action))
                resolved = await RunAsync(() => api.ResolveLegacyWebPaymentAsync(old.OrderId,
                    new LegacyWebPaymentResolution(positive, reference.Text, note.Text), CancellationToken.None));
        }
        else if (selected is VnpayReviewItem item)
        {
            string action = positive ? "đã hoàn tiền ngoài hệ thống" : "VNPAY chưa thu tiền";
            if (Confirm(item.OrderCode, action))
                resolved = await RunAsync(() => api.ResolveVnpayAsync(item.AttemptId,
                    new VnpayReviewResolution(positive, reference.Text, note.Text), CancellationToken.None));
        }
        if (resolved)
        {
            reference.Clear();
            note.Clear();
            bool canReview = true;
            if (legacy && positive && await RunAsync(async () =>
                    canReview = await api.HasOtherRefundReviewerAsync(CancellationToken.None)) && !canReview)
                MessageBox.Show(this, "Nếu suất của đơn này đã hủy hoặc ghế đã bị khóa, đơn vừa được đưa vào hàng chờ duyệt hoàn tiền.\n\n" +
                    ManagerUi.NoRefundReviewer, "Đối soát đơn Web cũ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            await LoadDataAsync();
        }
    }

    private bool Confirm(string order, string action) =>
        MessageBox.Show(this, $"Ghi nhận đơn {order} {action}?" +
            (reference.Text.Trim() is { Length: > 0 } code ? $"\n\nMã giao dịch: {code}" : string.Empty), "Xác nhận đối soát",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
