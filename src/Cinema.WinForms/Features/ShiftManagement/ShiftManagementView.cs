using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShiftManagement;

public partial class ShiftManagementView : UserControl
{
    private readonly Label[][] historyLabels;
    private readonly LinkLabel editOpeningCash = new()
    {
        Text = "Sửa quỹ đầu ca", Dock = DockStyle.Top, Height = 28, Margin = new Padding(0),
        TextAlign = ContentAlignment.MiddleRight, LinkColor = UiTheme.Primary, Visible = false
    };
    private PosShiftOverview? overview;

    public ShiftManagementView()
    {
        InitializeComponent();
        layoutCurrentShift.Controls.Add(editOpeningCash, 0, 11);
        editOpeningCash.LinkClicked += (_, _) =>
        {
            if (overview?.Current is { CanEditOpeningCash: true } current)
                OpeningCashEditRequested?.Invoke(current);
        };
        historyLabels =
        [
            [lblHistoryDate1, lblHistoryStation1, lblHistoryVariance1, lblHistoryStatus1],
            [lblHistoryDate2, lblHistoryStation2, lblHistoryVariance2, lblHistoryStatus2],
            [lblHistoryDate3, lblHistoryStation3, lblHistoryVariance3, lblHistoryStatus3],
            [lblHistoryDate4, lblHistoryStation4, lblHistoryVariance4, lblHistoryStatus4]
        ];
        foreach (var labels in historyLabels)
        {
            foreach (var label in labels)
                label.Click += (_, _) =>
                {
                    if (label.Tag is int id)
                        HandoverRequested?.Invoke(id);
                };
        }
    }

    internal event Action<string?>? OpenShiftRequested;
    internal event Action<int>? HandoverRequested;
    internal event Action<PosShiftDetail>? OpeningCashEditRequested;
    internal event Action? ReloadRequested;
    internal int? CurrentShiftId => overview?.Current?.Shift.Id;

    internal void ShowOverview(PosShiftOverview? result, string employee, string? message = null, bool loading = false)
    {
        overview = result;
        var current = result?.Current;
        lblShiftStatus.Text = message ?? (current is null ? "Chưa mở ca" : "Đang trong ca");
        lblEmployeeValue.Text = current?.Shift.Employee ?? employee;
        lblShiftCodeValue.Text = current?.Shift.Code ?? "—";
        lblTerminalValue.Text = current?.Shift.Terminal ?? "—";
        lblOpenedAtValue.Text = current?.Shift.OpenedAt.ToOffset(CinemaLocalTime.Offset).ToString("HH:mm") ?? "—";
        lblStartingCashValue.Text = current is null ? "—" : AuditoriumSeat.FormatPrice(current.OpeningCash);
        editOpeningCash.Visible = !loading && current?.CanEditOpeningCash == true;
        lblInvoicesValue.Text = current?.Orders.ToString() ?? "—";
        lblTicketsValue.Text = current is null ? "—" : $"{current.Tickets} / {current.CancelledTickets}";
        lblTurnoverValue.Text = current is null ? "—" : AuditoriumSeat.FormatPrice(current.GrossSales);
        btnCloseShift.Text = current is not null ? "Kết ca & bàn giao  →" :
            result is not null ? "Mở ca" : "Tải lại";
        btnCloseShift.Enabled = !loading;

        bool emptyHistory = result is not null && result.History.Count == 0;
        for (int index = 0; index < historyLabels.Length; index++)
        {
            var labels = historyLabels[index];
            var row = result?.History.ElementAtOrDefault(index);
            if (row is null)
            {
                if (emptyHistory && index == 0)
                {
                    labels[0].Visible = false;
                    labels[1].Text = "Chưa có lịch sử ca làm.";
                    labels[1].ForeColor = UiTheme.TextMuted;
                    labels[1].Visible = true;
                    labels[2].Visible = false;
                    labels[3].Visible = false;
                }
                else
                {
                    foreach (var label in labels)
                        label.Visible = false;
                }
                foreach (var label in labels)
                {
                    label.Tag = null;
                    label.Cursor = Cursors.Default;
                }
                continue;
            }

            labels[0].Text = row.WorkDate.ToString("dd/MM/yyyy");
            labels[1].Text = $"{row.Label} · {row.Terminal}";
            labels[1].ForeColor = UiTheme.TextMain;
            labels[2].Text = row.Difference is decimal difference ? AuditoriumSeat.FormatPrice(difference) : "—";
            labels[3].Text = row.ClosedOnBehalfBy is null ? StatusText(row) : "Đã đóng hộ";
            foreach (var label in labels)
            {
                label.Visible = true;
                bool canOpen = row.NeedsRecount || row.ClosedOnBehalfBy is not null;
                label.Tag = canOpen ? row.Id : null;
                label.Cursor = canOpen ? Cursors.Hand : Cursors.Default;
            }
        }
    }

    internal static string StatusText(PosShiftRow row) => row.Status switch
    {
        "Open" => "Đang mở",
        "Reconciled" => "Đã đối soát",
        _ => row.NeedsRecount ? "Kiểm đếm lại" : "Chờ duyệt"
    };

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
        Size minimumSize = LogicalToDeviceUnits(new Size(800, 435));
        layoutDashboard.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private void BtnCloseShift_Click(object? sender, EventArgs e)
    {
        if (overview?.Current is { } current)
            HandoverRequested?.Invoke(current.Shift.Id);
        else if (overview is not null)
            OpenShiftRequested?.Invoke(overview.History.FirstOrDefault()?.Terminal);
        else
            ReloadRequested?.Invoke();
    }
}
