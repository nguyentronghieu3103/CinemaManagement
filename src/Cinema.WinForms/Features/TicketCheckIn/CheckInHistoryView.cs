using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

public partial class CheckInHistoryView : UserControl
{
    private PosScanHistoryFilter filter;
    private int page = 1;
    private readonly Button btnUndo = new()
    {
        Text = "Hoàn tác", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, UseMnemonic = false,
        AccessibleName = "Hoàn tác lượt qua cổng đang chọn"
    };

    public CheckInHistoryView()
    {
        InitializeComponent();
        btnUndo.Font = btnAll.Font;
        btnUndo.Margin = btnRejectedFilter.Margin;
        btnRejectedFilter.Margin = btnSuccess.Margin;
        btnUndo.Click += (_, _) =>
        {
            if (SelectedEntry is { CanUndo: true } entry)
                UndoRequested?.Invoke([entry.ScanId], entry.SeatCode ?? string.Empty);
        };
        layoutFilters.ColumnCount++;
        layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, layoutFilters.ColumnStyles[1].Width * 0.8F));
        layoutFilters.Controls.Add(btnUndo, layoutFilters.ColumnCount - 1, 0);
        gridHistory.SelectionChanged += (_, _) => UpdateUndoButton();
        UpdateUndoButton();
        btnRejectedFilter.Text = "Bị từ chối";
        btnAll.Click += (_, _) => SelectFilter(PosScanHistoryFilter.All);
        btnSuccess.Click += (_, _) => SelectFilter(PosScanHistoryFilter.Admitted);
        btnRejectedFilter.Click += (_, _) => SelectFilter(PosScanHistoryFilter.Rejected);
        btnPrevious.Click += (_, _) => PageRequested?.Invoke(page - 1, filter, txtSearch.Text.Trim(), false);
        btnNext.Click += (_, _) => PageRequested?.Invoke(page + 1, filter, txtSearch.Text.Trim(), false);
        txtSearch.TextChanged += (_, _) => PageRequested?.Invoke(1, filter, txtSearch.Text.Trim(), true);
    }

    internal event EventHandler? BackRequested;
    internal event Action<IReadOnlyList<long>, string>? UndoRequested;
    internal event Action<int, PosScanHistoryFilter, string, bool>? PageRequested;

    /// <summary>Lần tải lại tiếp theo giữ nguyên trang, bộ lọc và ô tìm.</summary>
    internal void Reload() => PageRequested?.Invoke(page, filter, txtSearch.Text.Trim(), false);

    internal void ShowFrom(string backText, PosCheckInSession session)
    {
        btnBack.Text = "‹  " + backText;
        SetMetrics(session);
        lblRejectedValue.Text = "— lượt";
        ApplyFilter(PosScanHistoryFilter.All);
        txtSearch.Clear();
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    internal void ShowMessage(string message)
    {
        gridHistory.Rows.Clear();
        UpdateRows(message);
        lblCount.Text = "— lượt quét";
        lblPageNumber.Text = "—";
        btnPrevious.Enabled = false;
        btnNext.Enabled = false;
    }

    internal void ShowPage(PosScanHistoryPage result)
    {
        SetMetrics(result.Session);
        lblRejectedValue.Text = $"{result.RejectedCount} lượt";
        gridHistory.Rows.Clear();
        foreach (var entry in result.Entries)
        {
            int index = gridHistory.Rows.Add(entry.ScannedAt.ToString("HH:mm:ss dd/MM"), entry.TicketCode ?? "—",
                entry.SeatCode ?? "—", entry.SeatType ?? "—", entry.EmployeeName,
                TicketScanStatusText.Get(entry.Status), entry.Detail ?? string.Empty);
            gridHistory.Rows[index].Tag = entry;
        }
        UpdateUndoButton();
        UpdateRows("Không có lượt quét phù hợp.");
        page = result.Page;
        lblCount.Text = $"{result.TotalEntries} lượt quét";
        lblPageNumber.Text = $"{page}/{result.PageCount}";
        btnPrevious.Enabled = page > 1;
        btnNext.Enabled = page < result.PageCount;
    }

    private PosScanHistoryEntry? SelectedEntry =>
        gridHistory.SelectedRows.Count == 0 ? null : gridHistory.SelectedRows[0].Tag as PosScanHistoryEntry;

    private void UpdateUndoButton()
    {
        btnUndo.Enabled = SelectedEntry?.CanUndo == true;
        btnUndo.BackColor = btnUndo.Enabled ? Color.White : Color.FromArgb(226, 232, 240);
        btnUndo.ForeColor = Color.FromArgb(153, 27, 27);
        btnUndo.FlatAppearance.BorderColor = btnUndo.Enabled ? btnUndo.ForeColor : btnUndo.BackColor;
    }

    private void SetMetrics(PosCheckInSession session)
    {
        lblSession.Text = $"{session.AuditoriumName}  ·  {session.MovieTitle}  ·  Suất {session.StartsAt:HH:mm}";
        lblSoldValue.Text = $"{session.SoldCount} vé";
        lblAdmittedValue.Text = $"{session.AdmittedCount} vé";
        lblRemainingValue.Text = $"{Math.Max(0, session.SoldCount - session.AdmittedCount)} vé";
    }

    private void SelectFilter(PosScanHistoryFilter value)
    {
        ApplyFilter(value);
        PageRequested?.Invoke(1, filter, txtSearch.Text.Trim(), false);
    }

    private void ApplyFilter(PosScanHistoryFilter value)
    {
        filter = value;
        StyleFilter(btnAll, filter == PosScanHistoryFilter.All);
        StyleFilter(btnSuccess, filter == PosScanHistoryFilter.Admitted);
        StyleFilter(btnRejectedFilter, filter == PosScanHistoryFilter.Rejected);
    }

    private static void StyleFilter(Button button, bool active)
    {
        button.BackColor = active ? Color.FromArgb(37, 99, 235) : Color.White;
        button.ForeColor = active ? Color.White : Color.FromArgb(15, 23, 42);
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
        Size minimumSize = LogicalToDeviceUnits(new Size(828, 544));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void UpdateRows(string message)
    {
        bool empty = gridHistory.Rows.Count == 0;
        lblEmptyState.Text = message;
        lblEmptyState.Visible = empty;
        gridHistory.Dock = empty ? DockStyle.Top : DockStyle.Fill;
        if (empty)
            gridHistory.Height = gridHistory.ColumnHeadersHeight;
    }

    private void BtnBack_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);
}
