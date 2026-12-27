using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.TicketSales;

public partial class SaleTicketCard : UserControl
{
    public SaleTicketCard()
    {
        InitializeComponent();
    }

    internal event EventHandler? PrintRequested;

    internal void ShowTicket(ShowtimeSelectedEventArgs selection, IReadOnlyList<IssuedTicket> tickets, int index, int pageSize)
    {
        ShowtimeOption showtime = selection.Showtime;
        lblFilm.Text = selection.MovieTitle;
        lblSession.Text = $"{showtime.StartsAt:dd/MM/yyyy  ·  HH:mm}";
        lblRoomAndType.Text = $"{SeatSelectionContext.RoomCaption(showtime.Room)} · {tickets.Count} vé";
        lblSeat.Font = lblRoomAndType.Font;
        lblSeat.Text = string.Join(", ", tickets.Skip(index).Take(pageSize).Select(t => t.Seat.Code));
        lblTicketCode.Text = tickets.Count == 1 ? tickets[0].Code : $"1 mã QR cho {tickets.Count} vé";
        ShowQr(Cinema.Shared.OrderTicketQr.Create(tickets.Select(t => t.QrToken)));
        btnPrintTicket.Text = "In vé";
        btnPrintTicket.AccessibleName = AccessibleName = $"In chung {tickets.Count} vé";
    }

    internal void ClearTicket()
    {
        lblFilm.Text = lblSession.Text = lblRoomAndType.Text = lblSeat.Text = lblTicketCode.Text = string.Empty;
        ShowQr(null);
        btnPrintTicket.AccessibleName = AccessibleName = string.Empty;
    }

    private void BtnPrintTicket_Click(object? sender, EventArgs e) => PrintRequested?.Invoke(this, EventArgs.Empty);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            lblQr?.Image?.Dispose();
        base.Dispose(disposing);
    }

    private void ShowQr(string? token)
    {
        var prior = lblQr.Image;
        lblQr.Text = string.Empty;
        lblQr.AccessibleName = "Mã QR soát vé";
        lblQr.Image = token is null ? null : QrBitmap.Create(token, 2);
        prior?.Dispose();
    }
}
