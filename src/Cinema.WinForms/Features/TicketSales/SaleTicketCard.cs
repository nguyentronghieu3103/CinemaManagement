using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.TicketSales;

public partial class SaleTicketCard : UserControl
{
    public SaleTicketCard()
    {
        InitializeComponent();
    }

    internal event EventHandler? PrintRequested;

    internal void ShowTicket(ShowtimeSelectedEventArgs selection, IssuedTicket ticket)
    {
        ShowtimeOption showtime = selection.Showtime;
        lblFilm.Text = selection.MovieTitle;
        lblSession.Text = $"{showtime.StartsAt:dd/MM/yyyy  ·  HH:mm}";
        lblRoomAndType.Text = $"{SeatSelectionContext.RoomCaption(showtime.Room)} · {ticket.Seat.TypeName} · {AuditoriumSeat.FormatPrice(ticket.Seat.Price)}";
        lblSeat.Text = ticket.Seat.Code;
        lblTicketCode.Text = ticket.Code;
        ShowQr(ticket.QrToken);
        btnPrintTicket.AccessibleName = $"In vé ghế {ticket.Seat.Code}";
        AccessibleName = $"Vé xem phim ghế {ticket.Seat.Code}";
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

    private void ShowQr(Guid? token)
    {
        var prior = lblQr.Image;
        lblQr.Text = string.Empty;
        lblQr.AccessibleName = "Mã QR soát vé";
        lblQr.Image = token is Guid id ? QrBitmap.Create(id.ToString("N"), 1) : null;
        prior?.Dispose();
    }
}
