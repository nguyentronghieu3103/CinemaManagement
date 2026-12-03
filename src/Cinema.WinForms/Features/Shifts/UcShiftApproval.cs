using System.Text.Json;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.ShiftManagement;

namespace Cinema.WinForms.Features.Shifts
{
    public partial class UcShiftApproval : UserControl
    {
        private readonly InternalPosApiClient? api;
        private readonly CancellationTokenSource lifetime = new();
        private readonly Button movements = new() { Text = "Xem giao dịch", Size = new Size(122, 36) };
        private readonly Button reload = new() { Text = "Tải lại", Size = new Size(82, 28), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        private PosShiftReviewDetail? selected;
        private bool busy;

        public UcShiftApproval()
        {
            InitializeComponent();
            UiTheme.StyleGrid(gridShifts);
            gridShifts.AllowUserToAddRows = false;
            gridShifts.SelectionChanged += async (_, _) => await RunAsync(LoadDetailAsync);
            btnApprove.Click += async (_, _) => await ReviewAsync(true);
            btnReject.Click += async (_, _) => await ReviewAsync(false);
            movements.Click += (_, _) => ShowMovements();
            rightCard.Controls.Add(movements);
            reload.SetBounds(Math.Max(0, leftCard.ClientSize.Width - 94), 7, 82, 28);
            reload.Click += async (_, _) => await RunAsync(LoadQueueAsync);
            leftCard.Controls.Add(reload);
            reload.BringToFront();
            Disposed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
            rightCard.Resize += (_, _) => LayoutRightCard();
            Load += async (_, _) =>
            {
                RenderDetail();
                UpdateActions();
                await RunAsync(LoadQueueAsync);
            };
            Controls.SetChildIndex(pnlHeader, 1);
            Controls.SetChildIndex(split, 0);
        }

        internal UcShiftApproval(InternalPosApiClient api) : this() => this.api = api;

        private async Task LoadQueueAsync(InternalPosApiClient client, CancellationToken ct)
        {
            var shifts = await client.GetShiftReviewQueueAsync(ct);
            ct.ThrowIfCancellationRequested();
            int? prior = gridShifts.CurrentRow?.Tag as int?;
            gridShifts.Rows.Clear();
            foreach (var shift in shifts)
            {
                int index = gridShifts.Rows.Add(shift.Employee, $"{shift.Label} · {shift.Terminal}",
                    shift.ClosedAt?.ToOffset(CinemaLocalTime.Offset).ToString("dd/MM/yyyy HH:mm") ?? "—",
                    ShiftManagementView.StatusText(shift));
                var row = gridShifts.Rows[index];
                row.Tag = shift.Id;
                if (prior == shift.Id)
                    gridShifts.CurrentCell = row.Cells[0];
            }
            await LoadDetailAsync(client, ct);
        }

        private async Task LoadDetailAsync(InternalPosApiClient client, CancellationToken ct)
        {
            selected = gridShifts.CurrentRow?.Tag is int id ? await client.GetShiftReviewAsync(id, ct) : null;
            ct.ThrowIfCancellationRequested();
            RenderDetail();
        }

        private async Task ReviewAsync(bool approve)
        {
            if (busy || selected?.Detail is not { Shift.CanReview: true } detail)
                return;

            string? note = null;
            if (approve)
            {
                if (MessageBox.Show(this, $"Duyệt đối soát ca {detail.Shift.Code}?", "Duyệt ca",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }
            else
            {
                using var dialog = new RejectShiftModal();
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                    return;
                note = dialog.Reason;
            }

            await RunAsync(async (client, ct) =>
            {
                selected = await client.ReviewShiftAsync(detail.Shift.Id, new(detail.Version, approve, note), ct);
                ct.ThrowIfCancellationRequested();
                if (gridShifts.CurrentRow is { } row)
                    row.Cells[colStatus.Index].Value = ShiftManagementView.StatusText(selected.Detail.Shift);
                RenderDetail();
            });
        }

        private async Task RunAsync(Func<InternalPosApiClient, CancellationToken, Task> operation)
        {
            if (api is not { } client || busy || IsDisposed)
                return;
            busy = true;
            UpdateActions();
            try
            {
                await operation(client, lifetime.Token);
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
            }
            catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
            {
                if (!IsDisposed)
                {
                    selected = null;
                    RenderDetail();
                    lblNote.Text = ex is PosPaymentApiException problem ? problem.Message : "Chưa tải được dữ liệu ca. Bấm Tải lại để thử lại.";
                    LayoutRightCard();
                }
            }
            finally
            {
                busy = false;
                if (!IsDisposed)
                    UpdateActions();
            }
        }

        private void RenderDetail()
        {
            var detail = selected?.Detail;
            lblRightTitle.Text = detail is null ? "Hồ sơ đối soát" : $"{detail.Shift.Label} · {detail.Shift.Terminal}";
            info1Lbl.Text = "Quỹ đầu ca";
            info2Lbl.Text = "Thu tiền mặt";
            info3Lbl.Text = "Thu qua ngân hàng";
            info4Lbl.Text = "Hoàn tiền mặt";
            info1Val.Text = Format(detail?.OpeningCash);
            info2Val.Text = Format(detail?.CashSales);
            info3Val.Text = Format(detail?.BankSales);
            info4Val.Text = Format(detail?.CashRefunds);
            line1Val.Text = Format(detail?.ExpectedCash);
            line2Val.Text = Format(detail?.CountedCash);
            line3Val.Text = Format(detail?.Shift.Difference);
            line3Val.ForeColor = detail?.Shift.Difference is null or 0 ? UiTheme.Success : UiTheme.Danger;
            lblNote.Text = detail is null ? "Chọn ca để xem chi tiết." :
                $"Ghi chú bàn giao: {detail.ClosingNote ?? "—"}" +
                (detail.Shift.ReviewNote is { Length: > 0 } note ? $"\nGhi chú quản lý: {note}" : "") +
                (detail.ReviewedBy is { Length: > 0 } reviewer ? $"\nĐã duyệt bởi {reviewer}." : "");
            LayoutRightCard();
        }

        private void UpdateActions()
        {
            gridShifts.Enabled = reload.Enabled = !busy;
            btnApprove.Enabled = btnReject.Enabled = !busy && selected?.Detail.Shift.CanReview == true;
            movements.Enabled = !busy && selected?.RecentMovements.Count > 0;
        }

        private void ShowMovements()
        {
            if (selected is not { } detail)
                return;
            using var dialog = new Form
            {
                Text = $"Giao dịch gần nhất · {detail.Detail.Shift.Terminal}",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(760, 400)
            };
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            grid.Columns.Add("date", "Thời gian");
            grid.Columns.Add("order", "Mã đơn");
            grid.Columns.Add("kind", "Giao dịch");
            grid.Columns.Add("method", "Phương thức");
            grid.Columns.Add("amount", "Số tiền");
            foreach (var movement in detail.RecentMovements)
                grid.Rows.Add(movement.Time.ToOffset(CinemaLocalTime.Offset).ToString("dd/MM/yyyy HH:mm"),
                    movement.OrderCode, movement.Kind == "Refund" ? "Hoàn tiền" : "Bán hàng",
                    movement.Method == "Cash" ? "Tiền mặt" : movement.Method ?? "—", Format(movement.Amount));
            dialog.Controls.Add(grid);
            dialog.ShowDialog(FindForm());
        }

        private static string Format(decimal? amount) => amount is decimal value ? AuditoriumSeat.FormatPrice(value) : "—";

        private void LayoutRightCard()
        {
            const int pad = 12;
            const int gap = 10;
            rightCard.AutoScroll = true;
            int available = rightCard.ClientSize.Width - 2 * pad - 3 * gap;
            int cardWidth = Math.Max(120, available / 4);
            var cards = new[] { info1, info2, info3, info4 };
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Left = pad + i * (cardWidth + gap);
                cards[i].Width = cardWidth;
                cards[i].Top = 55;
            }

            foreach (var line in new[] { line1, line2, line3 })
            {
                line.Left = pad;
                line.Width = Math.Max(200, rightCard.ClientSize.Width - 2 * pad);
            }

            int rightEdge = rightCard.ClientSize.Width - pad;
            btnReject.Left = rightEdge - btnReject.Width;
            btnApprove.Left = btnReject.Left - gap - btnApprove.Width;
            lblNote.Left = movements.Left = pad;
            lblNote.MaximumSize = new Size(Math.Max(100, rightCard.ClientSize.Width - 2 * pad), 0);
            int top = Math.Max(324, lblNote.Bottom + gap);
            btnApprove.Top = btnReject.Top = top;
            movements.Top = btnApprove.Left < movements.Right + gap ? btnApprove.Bottom + gap : top;
        }
    }
}
