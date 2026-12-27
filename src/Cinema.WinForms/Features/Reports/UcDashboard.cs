using System;
using System.Text.Json;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Reporting;

namespace Cinema.WinForms.Features.Reports
{
    /// <summary>
    /// Dashboard Quản lý.
    /// - Biểu đồ cột: luôn là doanh thu 7 ngày gần nhất.
    /// - KPI, biểu đồ tròn theo thể loại, Top 5 phim và file xuất: theo kỳ báo cáo đang lọc.
    /// - Tự làm mới mỗi 60 giây (không bật hộp thoại lỗi khi tự làm mới).
    /// </summary>
    public partial class UcDashboard : UserControl
    {
        private enum Period { Today, Last7Days, ThisMonth, LastMonth, Custom }

        private const int MaxRangeDays = 366;

        private readonly InternalManagerApiClient? api;
        private readonly CancellationTokenSource lifetime = new();
        private readonly System.Windows.Forms.Timer autoRefresh = new() { Interval = 60_000 };
        private readonly ComboBox cboPeriod = ManagerUi.FilterBox(150, "Hôm nay", "7 ngày qua", "Tháng này", "Tháng trước", "Tùy chọn");
        private readonly DateTimePicker dtpFrom = DatePicker();
        private readonly DateTimePicker dtpTo = DatePicker();
        private readonly Panel genreCard = new() { BackColor = UiTheme.CardBg, Dock = DockStyle.Fill, Margin = Padding.Empty };
        private readonly Label lblGenreTitle = new() { AutoSize = true, Location = new Point(14, 12), Text = "Tỷ trọng vé theo thể loại" };

        private ManagerDashboard? trend;
        private ManagerReportSummary? summary;
        private bool loading;
        private bool reloadPending;
        private bool settingPeriod;

        public UcDashboard()
        {
            InitializeComponent();
            SetupRuntime();
        }

        internal UcDashboard(InternalManagerApiClient api) : this()
        {
            this.api = api;
            btnExportExcel.Enabled = btnExportPdf.Enabled = true;
            Load += async (_, _) => await LoadAsync(includeTrend: true, silent: false);
            autoRefresh.Tick += async (_, _) => await SessionHandler.InBackgroundAsync(() => LoadAsync(includeTrend: true, silent: true));
            autoRefresh.Start();
        }

        internal event Action? RefundQueueRequested;
        internal event Action<int>? PendingRefundsChanged;

        internal Task ReloadAsync() => LoadAsync(includeTrend: true, silent: true);

        private DateOnly RangeFrom => DateOnly.FromDateTime(dtpFrom.Value);

        private DateOnly RangeTo => DateOnly.FromDateTime(dtpTo.Value);

        private string RangeText => RangeFrom == RangeTo
            ? $"{RangeFrom:dd/MM/yyyy}"
            : $"{RangeFrom:dd/MM/yyyy} – {RangeTo:dd/MM/yyyy}";

        private void SetupRuntime()
        {
            lblKpi1Title.Text = "Doanh thu";
            lblKpi2Title.Text = "Vé đã bán";
            lblKpi3Title.Text = "Tỷ lệ lấp đầy";
            lblKpi1Value.Text = lblKpi2Value.Text = lblKpi3Value.Text = lblKpi4Value.Text = "—";
            lblKpi1Desc.Text = lblKpi2Desc.Text = lblKpi3Desc.Text = "Đang tải dữ liệu…";
            lnkKpi4Desc.Text = "Mở danh sách yêu cầu";
            lnkKpi4Desc.Click += (_, _) => RefundQueueRequested?.Invoke();

            btnExportExcel.Text = "Xuất Excel (.csv)";
            btnExportExcel.Enabled = btnExportPdf.Enabled = false;
            btnExportExcel.Click += async (_, _) => await ExportAsync(pdf: false);
            btnExportPdf.Click += async (_, _) => await ExportAsync(pdf: true);

            SetupPeriodFilter();
            SetupCharts();

            Disposed += (_, _) =>
            {
                autoRefresh.Dispose();
                lifetime.Cancel();
                lifetime.Dispose();
            };

            // Z-order: higher index docks first; Fill docks last (index 0)
            Controls.SetChildIndex(pnlHeader, 2);
            Controls.SetChildIndex(tlpKpi, 1);
            Controls.SetChildIndex(tlpBottom, 0);
        }

        // ---------------------------------------------------------------- Bộ lọc kỳ báo cáo

        private static DateTimePicker DatePicker() => new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd/MM/yyyy",
            Width = 120,
            Font = UiTheme.Body,
            MaxDate = DateTime.Today.AddDays(1).AddTicks(-1),
            Value = DateTime.Today
        };

        private void SetupPeriodFilter()
        {
            pnlHeader.Height = 104;
            var lblPeriod = new Label { AutoSize = true, Font = UiTheme.Body, ForeColor = UiTheme.TextMuted, Text = "Kỳ báo cáo:" };
            var lblFrom = new Label { AutoSize = true, Font = UiTheme.Body, ForeColor = UiTheme.TextMuted, Text = "Từ" };
            var lblTo = new Label { AutoSize = true, Font = UiTheme.Body, ForeColor = UiTheme.TextMuted, Text = "đến" };

            const int top = 68;
            lblPeriod.Location = new Point(0, top + 4);
            cboPeriod.Location = new Point(88, top);
            lblFrom.Location = new Point(cboPeriod.Right + 16, top + 4);
            dtpFrom.Location = new Point(lblFrom.Left + 28, top);
            lblTo.Location = new Point(dtpFrom.Right + 8, top + 4);
            dtpTo.Location = new Point(lblTo.Left + 34, top);
            pnlHeader.Controls.AddRange(new Control[] { lblPeriod, cboPeriod, lblFrom, dtpFrom, lblTo, dtpTo });

            cboPeriod.SelectedIndex = (int)Period.ThisMonth;
            ApplyPeriod(Period.ThisMonth);
            cboPeriod.SelectedIndexChanged += async (_, _) =>
            {
                if (settingPeriod || (Period)cboPeriod.SelectedIndex == Period.Custom)
                    return;
                ApplyPeriod((Period)cboPeriod.SelectedIndex);
                await LoadAsync(includeTrend: false, silent: false);
            };
            dtpFrom.ValueChanged += async (_, _) => await OnCustomRangeChangedAsync(fromChanged: true);
            dtpTo.ValueChanged += async (_, _) => await OnCustomRangeChangedAsync(fromChanged: false);
        }

        private void ApplyPeriod(Period period)
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            (DateTime from, DateTime to) = period switch
            {
                Period.Today => (today, today),
                Period.Last7Days => (today.AddDays(-6), today),
                Period.LastMonth => (monthStart.AddMonths(-1), monthStart.AddDays(-1)),
                _ => (monthStart, today)
            };
            SetRange(from, to);
        }

        private void SetRange(DateTime from, DateTime to)
        {
            settingPeriod = true;
            try
            {
                dtpTo.Value = to;
                dtpFrom.Value = from;
            }
            finally
            {
                settingPeriod = false;
            }
        }

        /// <summary>Người dùng tự chọn ngày: chuyển kỳ sang "Tùy chọn", giữ Từ ≤ Đến và tối đa 366 ngày.</summary>
        private async Task OnCustomRangeChangedAsync(bool fromChanged)
        {
            if (settingPeriod)
                return;

            DateTime from = dtpFrom.Value.Date, to = dtpTo.Value.Date;
            if (from > to)
                (from, to) = fromChanged ? (from, from) : (to, to);
            if ((to - from).TotalDays >= MaxRangeDays)
                (from, to) = fromChanged ? (from, from.AddDays(MaxRangeDays - 1)) : (to.AddDays(1 - MaxRangeDays), to);
            if (to > DateTime.Today)
                to = DateTime.Today;
            SetRange(from, to);

            settingPeriod = true;
            cboPeriod.SelectedIndex = (int)Period.Custom;
            settingPeriod = false;
            await LoadAsync(includeTrend: false, silent: false);
        }

        // ---------------------------------------------------------------- Tải dữ liệu

        /// <summary>
        /// Tải số liệu theo kỳ (KPI, thể loại, Top phim) và, nếu cần, xu hướng 7 ngày + yêu cầu hoàn chờ duyệt.
        /// Nếu đang tải dở thì đánh dấu để tải lại ngay sau đó, không bỏ lỡ thay đổi bộ lọc.
        /// </summary>
        private async Task LoadAsync(bool includeTrend, bool silent)
        {
            if (api is null || IsDisposed)
                return;
            if (loading)
            {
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
                        await FetchAndRenderAsync(api, includeTrend);
                    }
                    catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException
                                                   or JsonException or OperationCanceledException)
                    {
                    }
                }
                else
                {
                    await ManagerUi.RunAsync(this, () => FetchAndRenderAsync(api, includeTrend),
                        "Chưa tải được số liệu Dashboard. Hãy kiểm tra kết nối máy chủ.");
                }
            }
            finally
            {
                loading = false;
            }

            if (reloadPending)
            {
                reloadPending = false;
                await LoadAsync(includeTrend: true, silent);
            }
        }

        private async Task FetchAndRenderAsync(InternalManagerApiClient client, bool includeTrend)
        {
            var summaryTask = client.GetReportSummaryAsync(RangeFrom, RangeTo, lifetime.Token);
            var trendTask = includeTrend ? client.GetDashboardAsync(lifetime.Token) : null;
            summary = await summaryTask;
            if (trendTask is not null)
                trend = await trendTask;
            if (!IsDisposed)
                Render();
        }

        private void Render()
        {
            if (summary is { } s)
            {
                lblSubtitle.Text = $"Kỳ báo cáo {RangeText} · cập nhật lúc {s.GeneratedAt:HH:mm}";
                lblKpi1Value.Text = ManagerUi.Money(s.Total);
                lblKpi1Desc.Text = $"Vé {ManagerUi.Money(s.TicketRevenue)} · Bắp nước {ManagerUi.Money(s.ConcessionRevenue)}";
                lblKpi2Value.Text = $"{ManagerUi.Number(s.Tickets)} vé";
                lblKpi2Desc.Text = $"{ManagerUi.Number(s.Orders)} hóa đơn" + (s.RefundedTickets > 0 ? $" · đã trừ {ManagerUi.Number(s.RefundedTickets)} vé hoàn" : string.Empty);
                lblKpi3Value.Text = ManagerUi.Percent(s.Occupancy);
                lblKpi3Desc.Text = $"{ManagerUi.Number(s.SoldSeats)} / {ManagerUi.Number(s.Seats)} ghế các suất trong kỳ";
            }

            if (trend is { } t)
            {
                lblKpi4Value.Text = $"{t.PendingRefunds} chờ duyệt";
                PendingRefundsChanged?.Invoke(t.PendingRefunds);
            }

            chartArea.Invalidate();
            genreCard.Invalidate();
            topCard.Invalidate();
        }

        // ---------------------------------------------------------------- Xuất báo cáo theo kỳ đang lọc

        private async Task ExportAsync(bool pdf)
        {
            if (api is null)
                return;

            DateOnly from = RangeFrom, to = RangeTo;
            string? path = null;
            if (!pdf)
            {
                using var save = new SaveFileDialog
                {
                    Filter = "Excel CSV (*.csv)|*.csv",
                    FileName = $"BaoCaoDoanhThu_{from:yyyyMMdd}_{to:yyyyMMdd}.csv"
                };
                if (save.ShowDialog(FindForm()) != DialogResult.OK)
                    return;
                path = save.FileName;
            }

            btnExportExcel.Enabled = btnExportPdf.Enabled = false;
            try
            {
                await ManagerUi.RunAsync(this, async () =>
                {
                    var report = await api.GetRevenueReportAsync(from, to, lifetime.Token);
                    if (pdf)
                    {
                        RevenueReportExporter.ShowPrintPreview(FindForm() ?? (IWin32Window)this, report);
                        return;
                    }

                    await RevenueReportExporter.SaveCsvAsync(report, path!, lifetime.Token);
                    MessageBox.Show(FindForm(), $"Đã lưu báo cáo {RangeText}: {path}", "Xuất Excel",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(FindForm(), $"Không ghi được file: {ex.Message}", "Xuất Excel",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                    btnExportExcel.Enabled = btnExportPdf.Enabled = true;
            }
        }
    }
}
