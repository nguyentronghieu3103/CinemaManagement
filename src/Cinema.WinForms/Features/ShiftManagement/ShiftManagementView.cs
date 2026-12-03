using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShiftManagement;

public partial class ShiftManagementView : UserControl
{
    private readonly Label[][] historyLabels;
    private PosShiftOverview? overview;

    public ShiftManagementView()
    {
        InitializeComponent();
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
    internal event Action? ReloadRequested;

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
        lblInvoicesValue.Text = current?.Orders.ToString() ?? "—";
        lblTicketsValue.Text = current is null ? "—" : $"{current.Tickets} / {current.CancelledTickets}";
        lblTurnoverValue.Text = current is null ? "—" : AuditoriumSeat.FormatPrice(current.GrossSales);
        btnCloseShift.Text = current is not null ? "Kết ca & bàn giao  →" :
            result is not null ? "Mở ca" : "Tải lại";
        btnCloseShift.Enabled = !loading;

        for (int index = 0; index < historyLabels.Length; index++)
        {
            var labels = historyLabels[index];
            var row = result?.History.ElementAtOrDefault(index);
            labels[0].Text = row?.WorkDate.ToString("dd/MM/yyyy") ?? "—";
            labels[1].Text = row is null ? "—" : $"{row.Label} · {row.Terminal}";
            labels[2].Text = row?.Difference is decimal difference ? AuditoriumSeat.FormatPrice(difference) : "—";
            labels[3].Text = row is null ? "—" : StatusText(row);
            foreach (var label in labels)
            {
                label.Tag = row is { NeedsRecount: true } ? row.Id : null;
                label.Cursor = row is { NeedsRecount: true } ? Cursors.Hand : Cursors.Default;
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
