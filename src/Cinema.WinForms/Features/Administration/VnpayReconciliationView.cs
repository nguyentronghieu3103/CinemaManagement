using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

internal sealed class VnpayReconciliationView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly bool legacy;
    private readonly DataGridView grid = AdminUi.Grid(("channel", "Kênh", 45), ("order", "Đơn hàng", 125),
        ("customer", "Khách", 110), ("phone", "Điện thoại", 80), ("showtime", "Suất chiếu", 190),
        ("amount", "Số tiền", 70), ("state", "Trạng thái", 90), ("bank", "Mã VNPAY", 85));
    private readonly TextBox reference = new() { Width = 175, MaxLength = PaymentReviewRules.MaxReferenceLength, PlaceholderText = "Mã giao dịch đối soát" };
    private readonly TextBox note = new() { Width = 220, MaxLength = PaymentReviewRules.MaxNoteLength, PlaceholderText = "Ghi chú đối soát" };
    private object? editing;

    internal VnpayReconciliationView(InternalAdminApiClient api, bool legacy = false)
        : base(legacy ? "Đối soát đơn Web cũ" : "Đối soát VNPAY")
    {
        this.api = api;
        this.legacy = legacy;
        if (legacy && grid.Columns["bank"] is { } referenceColumn)
            referenceColumn.HeaderText = "Mã Web cũ";
        foreach (string column in new[] { "customer", "phone", "showtime" })
            grid.Columns[column]!.Visible = !legacy;
        if (!legacy)
            reference.PlaceholderText = "Mã hoàn (khi đã hoàn)";
        var toolbar = AdminUi.Toolbar();
        var reload = AdminUi.Sized(UiTheme.PrimaryButton("Tải lại"), 85);
        var positive = AdminUi.Sized(UiTheme.PrimaryButton(legacy ? "Xác nhận đã thu" : "Ghi nhận đã hoàn"), 150);
        var unpaid = AdminUi.Sized(UiTheme.PrimaryButton("Xác nhận chưa thu"), 150);
        toolbar.Controls.AddRange([reload, reference, note, positive, unpaid]);
        var card = AdminUi.Card();
        card.Controls.Add(grid);
        card.Controls.Add(toolbar);
        Body.Controls.Add(card);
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
                grid.Rows[index].Cells["state"].Style.ForeColor = UiTheme.Danger;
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
