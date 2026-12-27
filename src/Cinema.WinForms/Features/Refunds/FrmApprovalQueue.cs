using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Orders;

namespace Cinema.WinForms.Features.Refunds;

public partial class FrmApprovalQueue : Form
{
    private readonly Button previous = UiTheme.SecondaryButton("‹ Trước");
    private readonly Button next = UiTheme.SecondaryButton("Sau ›");
    private readonly Button refresh = UiTheme.SecondaryButton("Tải lại");
    private readonly Button pickAll = UiTheme.SecondaryButton("Chọn tất cả");
    private readonly Button approvePicked = UiTheme.PrimaryButton("Duyệt các khoản đã chọn");
    private readonly DataGridViewCheckBoxColumn colPick = new() { HeaderText = "Chọn", FillWeight = 9, ReadOnly = true };
    /// <summary>Khoản đã tick và số tiền, giữ nguyên khi chuyển trang.</summary>
    private readonly Dictionary<int, decimal> picked = [];
    private readonly Label hint = new() { ForeColor = UiTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly InternalPosApiClient? api;
    private readonly int userId;
    private const int BatchSize = 25;
    private CancellationTokenSource? request;
    private bool busy;
    private int page = 1;
    private int pageCount = 1;

    public FrmApprovalQueue()
    {
        InitializeComponent();
        UiTheme.StyleGrid(gridQueue);
        Text = lblTitle.Text = "Duyệt yêu cầu hủy vé";
        colTicket.HeaderText = "Hóa đơn";
        colTicket.FillWeight = 24;
        colMovie.HeaderText = "Người gửi";
        colMovie.FillWeight = 18;
        colSeat.HeaderText = "Trạng thái";
        colSeat.FillWeight = 18;
        btnApprove.Text = "Duyệt hoàn tiền";
        btnReject.Text = "Từ chối";
        // Khung Designer đã co giãn theo cỡ chữ của máy, nên các nút thêm ở đây phải theo cùng tỷ lệ.
        float scaleX = ClientSize.Width / 980F, scaleY = ClientSize.Height / 520F;
        void Place(Control control, int x, int y, int width, int height) => control.SetBounds(
            (int)(x * scaleX), (int)(y * scaleY), (int)(width * scaleX), (int)(height * scaleY));
        Place(previous, 24, 462, 80, 36);
        Place(next, 110, 462, 80, 36);
        Place(refresh, 196, 462, 100, 36);
        Place(card, 24, 84, 932, 312);
        Place(hint, 24, 400, 470, 56);
        Place(pickAll, 502, 410, 126, 36);
        Place(approvePicked, 636, 410, 320, 36);
        gridQueue.Columns.Insert(0, colPick);
        Controls.AddRange([previous, next, refresh, hint, pickAll, approvePicked]);
        gridQueue.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == colPick.Index)
                TogglePick(gridQueue.Rows[e.RowIndex]);
        };
        gridQueue.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Space || gridQueue.CurrentRow is not { } row)
                return;
            TogglePick(row);
            e.Handled = true;
        };
        pickAll.Click += async (_, _) => await PickAllAsync();
        approvePicked.Click += async (_, _) => await ApprovePickedAsync();
        previous.Click += async (_, _) => await LoadAsync(page - 1);
        next.Click += async (_, _) => await LoadAsync(page + 1);
        refresh.Click += async (_, _) => await LoadAsync(page);
        gridQueue.CurrentCellChanged += (_, _) => UpdateButtons();
        btnApprove.Click += async (_, _) => await ReviewAsync(true);
        btnReject.Click += async (_, _) => await ReviewAsync(false);
        btnClose.Click += (_, _) => Close();
        UpdateButtons();
    }

    internal FrmApprovalQueue(InternalPosApiClient api, int userId) : this()
    {
        this.api = api;
        this.userId = userId;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadAsync(1);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        request?.Cancel();
        base.OnFormClosed(e);
    }

    private PosRefundSummary? Selected => gridQueue.CurrentRow?.Tag as PosRefundSummary;

    /// <summary>Chỉ chọn được khoản do rạp gây ra, đang chờ duyệt và không do chính mình tạo.</summary>
    private bool CanPick(PosRefundSummary refund) =>
        refund is { IsDisruption: true, Status: PosRefundStatus.Pending } && refund.RequestedBy != userId;

    private static bool HasAddOns(PosRefundSummary refund) => refund.AddOns is { Count: > 0 };

    /// <summary>Số tiền hoàn của vé và bắp nước mua thêm đi cùng.</summary>
    private static decimal Total(PosRefundSummary refund) => refund.Amount + (refund.AddOns?.Sum(item => item.Amount) ?? 0);

    private void TogglePick(DataGridViewRow row)
    {
        if (busy || row.Tag is not PosRefundSummary refund || !CanPick(refund))
            return;
        if (!picked.Remove(refund.Id))
            picked.Add(refund.Id, refund.Amount);
        ShowPicks();
    }

    private void ShowPicks()
    {
        foreach (DataGridViewRow row in gridQueue.Rows)
            if (row.Cells[colPick.Index] is DataGridViewCheckBoxCell cell && row.Tag is PosRefundSummary refund)
                cell.Value = picked.ContainsKey(refund.Id);
        UpdateButtons();
    }

    private Task PickAllAsync()
    {
        if (picked.Count > 0)
        {
            picked.Clear();
            ShowPicks();
            return Task.CompletedTask;
        }
        return RunAsync(async ct =>
        {
            var refunds = await api!.GetBatchableRefundsAsync(ct);
            if (ct.IsCancellationRequested)
                return;
            foreach (var refund in refunds)
                picked[refund.Id] = refund.Amount;
            ShowPicks();
            if (refunds.Length == 0)
                MessageBox.Show(this, "Không có khoản nào do rạp gây ra mà bạn được duyệt cùng lúc.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        });
    }

    private Task ApprovePickedAsync()
    {
        if (picked.Count == 0 || busy)
            return Task.CompletedTask;
        int[] ids = picked.Keys.ToArray();
        if (MessageBox.Show(this, $"Duyệt {ids.Length} khoản hoàn do rạp gây ra, tổng {OrderDisplay.Money(picked.Values.Sum())}?\n\n" +
                "Sau khi duyệt, Nhân viên sẽ chi tiền cho khách.", "Duyệt các khoản đã chọn",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return Task.CompletedTask;

        return RunAsync(async ct =>
        {
            int approved = 0;
            var failures = new List<PosRefundBatchFailure>();
            // Gửi từng nhóm nhỏ để mỗi lần gọi không quá thời gian chờ; mất kết nối thì các khoản chưa gửi vẫn được giữ chọn.
            foreach (var chunk in ids.Chunk(BatchSize))
            {
                lblSubtitle.Text = $"Đang duyệt {approved + failures.Count}/{ids.Length} khoản…";
                PosRefundBatchResult result;
                try
                {
                    result = await api!.ApproveRefundsAsync(chunk, ct);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested &&
                    ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
                {
                    lblSubtitle.Text = "Chưa duyệt xong. Bấm Tải lại để xem trạng thái mới nhất.";
                    MessageBox.Show(this, $"Đã duyệt {approved}/{ids.Length} khoản rồi dừng lại: " +
                        (ex is PosPaymentApiException ? ex.Message : "mất kết nối máy chủ.") +
                        "\n\nCác khoản còn lại vẫn đang được chọn, có thể bấm duyệt lại.", "Duyệt các khoản đã chọn",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (ct.IsCancellationRequested)
                    return;
                approved += result.Approved;
                failures.AddRange(result.Failures);
                foreach (int id in chunk)
                    picked.Remove(id);
            }
            await FetchAsync(page, ct);
            if (ct.IsCancellationRequested)
                return;
            MessageBox.Show(this, $"Đã duyệt {approved}/{ids.Length} khoản." + (failures.Count == 0 ? "" :
                    "\n\nChưa duyệt được:\n" + string.Join("\n", failures.Take(8).Select(item => $"{item.OrderCode}: {item.Reason}")) +
                    (failures.Count > 8 ? $"\n… và {failures.Count - 8} khoản khác" : "")), "Duyệt các khoản đã chọn",
                MessageBoxButtons.OK, failures.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        });
    }

    private void UpdateButtons()
    {
        pickAll.Text = picked.Count > 0 ? "Bỏ chọn" : "Chọn tất cả";
        pickAll.Enabled = !busy && api is not null;
        approvePicked.Text = picked.Count > 0 ? $"Duyệt các khoản đã chọn ({picked.Count})" : "Duyệt các khoản đã chọn";
        approvePicked.Enabled = !busy && picked.Count > 0;
        var selected = Selected;
        bool independentReviewer = selected is not null && selected.RequestedBy != userId;
        btnApprove.Enabled = !busy && independentReviewer && selected?.Status == PosRefundStatus.Pending;
        btnReject.Visible = selected is not { IsDisruption: true };
        btnReject.Enabled = !busy && independentReviewer;
        hint.Text = selected switch
        {
            null => string.Empty,
            { Status: PosRefundStatus.Approved } => "Đã duyệt, đang chờ Nhân viên chi tiền cho khách.",
            _ when !independentReviewer => "Bạn đã tạo khoản này, cần Quản lý khác hoặc Admin duyệt.",
            { IsDisruption: true } => "Do rạp hủy suất hoặc khóa ghế: khách luôn được hoàn tiền, nên khoản này chỉ duyệt, không từ chối.",
            _ when HasAddOns(selected) => "Gồm vé và bắp nước khách mua thêm. Duyệt hoặc từ chối một lần cho cả hai.",
            { IsCounterMistake: true } => "Quầy bán nhầm: không tính phí cho khách. Bạn có thể duyệt hoặc từ chối.",
            _ => string.Empty
        };
        previous.Enabled = !busy && page > 1;
        next.Enabled = !busy && page < pageCount;
        refresh.Enabled = !busy && api is not null;
    }

    private Task LoadAsync(int requestedPage) => RunAsync(ct => FetchAsync(requestedPage, ct));

    private async Task FetchAsync(int requestedPage, CancellationToken ct)
    {
        var result = await api!.GetRefundQueueAsync(requestedPage, ct);
        if (ct.IsCancellationRequested)
            return;
        page = result.Page;
        pageCount = result.PageCount;
        gridQueue.Rows.Clear();
        foreach (var refund in result.Requests)
        {
            int index = gridQueue.Rows.Add(picked.ContainsKey(refund.Id), refund.OrderCode + (HasAddOns(refund) ? " + bắp nước" : ""),
                refund.Requester, OrderDisplay.Status("Paid", refund.Status), OrderDisplay.Money(Total(refund)),
                refund.IsCounterMistake ? $"Quầy bán nhầm · {refund.Reason}" : refund.Reason);
            gridQueue.Rows[index].Tag = refund;
            if (!CanPick(refund))
                gridQueue.Rows[index].Cells[colPick.Index] = new DataGridViewTextBoxCell { Value = string.Empty };
        }
        lblSubtitle.Text = result.Total == 0 ? "Hiện chưa có yêu cầu chờ duyệt hoặc thực chi."
            : $"{result.Total} yêu cầu đang xử lý · Trang {page}/{pageCount}";
    }

    private Task ReviewAsync(bool approve)
    {
        if (Selected is not { } selected)
            return Task.CompletedTask;
        return RunAsync(async ct =>
        {
            var order = await api!.GetOrderAsync(selected.OrderId, ct);
            if (ct.IsCancellationRequested)
                return;
            if (order.Refund is not { } refund || refund.Id != selected.Id || refund.Status != selected.Status)
            {
                await FetchAsync(page, ct);
                return;
            }

            using var dialog = new Form
            {
                Text = approve ? "Duyệt yêu cầu hoàn tiền" : "Từ chối yêu cầu hoàn tiền",
                StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(610, 358),
                FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false
            };
            using var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(15), RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            using var details = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Text = string.Join(Environment.NewLine, [
                    $"Hóa đơn {refund.OrderCode}", $"{order.Order.Movie} · {order.Auditorium} · {order.ShowtimeStartsAt:dd/MM/yyyy HH:mm}",
                    $"Ghế {string.Join(", ", order.Tickets.Select(ticket => ticket.Seat))}",
                    $"Người gửi {refund.Requester} · {refund.RequestedAt:dd/MM/yyyy HH:mm}",
                    $"Lý do {refund.Reason}" + (refund.IsCounterMistake ? " · Quầy bán nhầm, không tính phí" : ""), refund.Note ?? string.Empty,
                    $"Đã trả {OrderDisplay.Money(refund.Paid)} · Phí {OrderDisplay.Money(refund.Fee)} · Hoàn {OrderDisplay.Money(refund.Amount)}",
                    ..(selected.AddOns ?? []).Select(item =>
                        $"Kèm bắp nước {item.OrderCode}: {item.Products} · Hoàn {OrderDisplay.Money(item.Amount)}"),
                    HasAddOns(selected) ? $"Tổng hoàn {OrderDisplay.Money(Total(selected))}, {(approve ? "duyệt" : "từ chối")} một lần cho cả vé và bắp nước." : string.Empty,
                    refund.PriorRefundId != null ? $"Đã ghi nhận trước đó {OrderDisplay.Money(refund.PriorPaidAmount)}." :
                        approve ? order.Quote.Detail : string.Empty
                ])
            };
            using var note = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, MaxLength = 400,
                PlaceholderText = approve ? "Ghi chú duyệt (tùy chọn)" : "Nhập lý do từ chối"
            };
            using var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            using var confirm = UiTheme.PrimaryButton(approve ? "Duyệt" : "Từ chối");
            confirm.Enabled = !approve || order.Quote.Allowed;
            confirm.Click += (_, _) =>
            {
                if (!approve && string.IsNullOrWhiteSpace(note.Text))
                {
                    MessageBox.Show(dialog, "Nhập lý do từ chối yêu cầu.", dialog.Text);
                    return;
                }
                dialog.DialogResult = DialogResult.OK;
            };
            using var cancel = UiTheme.SecondaryButton("Quay lại");
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.AddRange([confirm, cancel]);
            layout.Controls.Add(details, 0, 0);
            layout.Controls.Add(note, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            dialog.Controls.Add(layout);
            dialog.CancelButton = cancel;

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            await api.ReviewRefundAsync(refund.Id, new(approve, note.Text), ct);
            await FetchAsync(page, ct);
        });
    }

    private async Task RunAsync(Func<CancellationToken, Task> work)
    {
        if (api is null || busy)
            return;
        using var operation = new CancellationTokenSource();
        request = operation;
        busy = true;
        UpdateButtons();
        try
        {
            await work(operation.Token);
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!operation.IsCancellationRequested)
                MessageBox.Show(this, ex is PosPaymentApiException ? ex.Message : "Không tải được yêu cầu từ máy chủ.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            request = null;
            busy = false;
            if (!IsDisposed)
                UpdateButtons();
        }
    }
}
