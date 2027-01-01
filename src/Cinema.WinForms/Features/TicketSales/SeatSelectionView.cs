using System.ComponentModel;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.TicketSales;

public partial class SeatSelectionView : UserControl
{
    private readonly BindingList<AuditoriumSeat> selectedSeats = [];
    private ShowtimeSelectedEventArgs? currentShowtime;
    private Guid selectionId = Guid.NewGuid();
    private bool busy;
    private IReadOnlyList<PosShowtimeSeat> layoutSeats = [];

    public SeatSelectionView()
    {
        InitializeComponent();
        if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
        {
            ticketsBindingSource.DataSource = selectedSeats;
            if (gridSelectedSeats.Columns["colPrice"] is { } priceColumn)
            {
                priceColumn.DefaultCellStyle.FormatProvider = AuditoriumSeat.MoneyCulture;
            }

            seatMap.SeatClicked += SeatMap_SeatClicked;
            layoutWorkArea.SizeChanged += LayoutWorkArea_SizeChanged;
            UpdateSummary();
        }
    }

    internal event EventHandler? BackRequested;
    internal event Action<SeatSelectionContext>? ContinueRequested;
    internal ShowtimeSelectedEventArgs? ActiveShowtime => currentShowtime;

    internal void ShowFor(ShowtimeSelectedEventArgs selection, PosShowtimeSeatMap? map, string? notice = null,
        IReadOnlySet<int>? restoreSeats = null)
    {
        ResetSelection();
        currentShowtime = selection;
        layoutSeats = map?.Seats ?? [];
        string room = SeatSelectionContext.RoomCaption(map?.AuditoriumName ?? selection.Showtime.Room);
        lblShowtime.Text = $"{selection.MovieTitle}  ·  {room}  ·  {selection.Showtime.Format}";
        lblShowtimeDate.Text = $"{selection.Showtime.StartsAt:dd/MM/yyyy  ·  HH:mm}";
        var seats = map?.Seats.Select(seat => new AuditoriumSeat(seat.SeatId, seat.Row, seat.Column, seat.Code,
            seat.SeatType switch
            {
                "VIP" => SeatType.Vip,
                "Sweetbox" => SeatType.Couple,
                _ => SeatType.Standard
            }, seat.Price.GetValueOrDefault(), seat.Availability, seat.Price.HasValue, seat.ColumnSpan)).ToArray() ?? [];

        seatMap.Visible = seats.Length > 0;
        seatMap.SetSeats(seats, map?.RowCount ?? 0, map?.ColumnCount ?? 0, map?.ScreenType);
        selectionId = Guid.NewGuid();
        if (restoreSeats is not null)
        {
            foreach (var seat in seats.Where(seat => seat.CanSelect && restoreSeats.Contains(seat.Id)))
            {
                selectedSeats.Add(seat);
                seatMap.SetSelected(seat, true);
            }
        }

        UpdateSummary();
        ShowNotice(notice ?? (seats.Length == 0 ? "Chưa có sơ đồ ghế cho suất chiếu này."
            : seats.Any(seat => seat.Availability == PosSeatAvailability.Available && !seat.HasPrice)
                ? "Ghế chưa có giá vé không thể chọn." : string.Empty));
    }

    internal bool TryContinue()
    {
        if (busy || !Visible || currentShowtime is not { } showtime || selectedSeats.Count == 0)
        {
            return false;
        }

        var gaps = PosSeatSelectionRules.FindGaps(layoutSeats, selectedSeats.Select(seat => seat.Id).ToHashSet());
        if (gaps.Count > 0)
        {
            ShowNotice($"Không được chừa ghế {string.Join(", ", gaps.Select(seat => seat.Code))} trống giữa các vé đã chọn.");
            return true;
        }

        var seats = selectedSeats.OrderBy(seat => seat.Row).ThenBy(seat => seat.Column).ToArray();
        ContinueRequested?.Invoke(new SeatSelectionContext(showtime, seats, selectionId));
        return true;
    }

    private void SeatMap_SeatClicked(AuditoriumSeat seat)
    {
        if (selectedSeats.Contains(seat))
        {
            RemoveSeat(seat);
            return;
        }

        selectionId = Guid.NewGuid();
        selectedSeats.Add(seat);
        seatMap.SetSelected(seat, true);
        UpdateSummary();
    }

    private void RemoveSeat(AuditoriumSeat seat)
    {
        selectionId = Guid.NewGuid();
        selectedSeats.Remove(seat);
        seatMap.SetSelected(seat, false);
        UpdateSummary();
    }

    internal void ClearDraft()
    {
        if (currentShowtime is null)
        {
            return;
        }

        ResetSelection();
        currentShowtime = null;
        layoutSeats = [];
        seatMap.SetSeats([], 0, 0);
        lblShowtime.Text = lblShowtimeDate.Text = string.Empty;
        ShowNotice(string.Empty);
    }

    private void ResetSelection()
    {
        foreach (AuditoriumSeat seat in selectedSeats)
        {
            seatMap.SetSelected(seat, false);
        }

        selectedSeats.Clear();
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        lblSeatCount.Text = selectedSeats.Sum(seat => seat.Places).ToString();
        lblSubtotal.Text = AuditoriumSeat.FormatPrice(selectedSeats.Sum(seat => seat.Price));
        btnContinue.Enabled = !busy && selectedSeats.Count > 0;
        UpdateTicketPanel();
    }

    internal void SetBusy(bool value)
    {
        busy = value;
        seatMap.Enabled = gridSelectedSeats.Enabled = btnBack.Enabled = !value;
        btnContinue.Enabled = !value && selectedSeats.Count > 0;
    }

    internal void ShowNotice(string message)
    {
        lblNotice.Text = message;
        lblNotice.Visible = message.Length > 0;
    }

    private void UpdateTicketPanel()
    {
        bool hasSelection = selectedSeats.Count > 0;
        layoutWorkArea.ColumnStyles[1].Width = hasSelection
            ? Math.Max(LogicalToDeviceUnits(280), (float)Math.Round(layoutWorkArea.ClientSize.Width * 0.30))
            : 0;
        pnlSelectedTickets.Visible = hasSelection;
    }

    private void LayoutWorkArea_SizeChanged(object? sender, EventArgs e)
    {
        bool compact = layoutWorkArea.ClientSize.Height < LogicalToDeviceUnits(340);
        layoutTickets.RowStyles[0].Height = LogicalToDeviceUnits(compact ? 28 : 36);
        layoutTickets.RowStyles[1].Height = LogicalToDeviceUnits(compact ? 32 : 40);
        layoutTickets.RowStyles[3].Height = LogicalToDeviceUnits(compact ? 25 : 36);
        layoutTickets.RowStyles[4].Height = LogicalToDeviceUnits(compact ? 40 : 50);
        layoutTickets.RowStyles[5].Height = LogicalToDeviceUnits(compact ? 38 : 50);
        UpdateTicketPanel();
    }

    private void GridSelectedSeats_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.ColumnIndex == colRemove.Index &&
            gridSelectedSeats.Rows[e.RowIndex].DataBoundItem is AuditoriumSeat seat)
        {
            RemoveSeat(seat);
        }
    }

    private void BtnBack_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);

    private void BtnContinue_Click(object? sender, EventArgs e) => TryContinue();
}

internal sealed record SeatSelectionContext(
    ShowtimeSelectedEventArgs Showtime,
    IReadOnlyList<AuditoriumSeat> Seats,
    Guid SelectionId,
    PosSeatHold? Hold = null)
{
    /// <summary>Đơn chỉ bán bắp nước: không có suất chiếu và ghế.</summary>
    internal static SeatSelectionContext CounterSale { get; } = new(new ShowtimeSelectedEventArgs(0, "Chỉ bán bắp nước",
        new ShowtimeOption(0, default, string.Empty, string.Empty, 0, 0)), [], Guid.Empty);

    internal bool IsCounterSale => Seats.Count == 0;

    internal int? ShowtimeId => IsCounterSale ? null : Showtime.Showtime.Id;

    internal decimal TicketSubtotal => Hold?.TicketSubtotal ?? Seats.Sum(seat => seat.Price);

    internal int PlaceCount => Seats.Sum(seat => seat.Places);

    internal static string RoomCaption(string room) => room.StartsWith("P.", StringComparison.Ordinal)
        ? $"Phòng {room[2..]}"
        : room;
}
