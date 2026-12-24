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
    private readonly Label hint = new() { ForeColor = UiTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly InternalPosApiClient? api;
    private readonly int userId;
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
        previous.SetBounds(24, 462, 80, 36);
        next.SetBounds(110, 462, 80, 36);
        refresh.SetBounds(196, 462, 100, 36);
        card.Height = 326;
        hint.SetBounds(24, 414, 932, 40);
        Controls.AddRange([previous, next, refresh, hint]);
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

    private void UpdateButtons()
    {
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
            int index = gridQueue.Rows.Add(refund.OrderCode, refund.Requester, OrderDisplay.Status("Paid", refund.Status),
                OrderDisplay.Money(refund.Amount), refund.Reason);
            gridQueue.Rows[index].Tag = refund;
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
                    $"Lý do {refund.Reason}", refund.Note ?? string.Empty,
                    $"Đã trả {OrderDisplay.Money(refund.Paid)} · Phí {OrderDisplay.Money(refund.Fee)} · Hoàn {OrderDisplay.Money(refund.Amount)}",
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
