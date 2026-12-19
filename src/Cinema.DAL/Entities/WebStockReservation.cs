namespace Cinema.DAL.Entities;

public sealed class WebStockReservation
{
    public Guid AttemptId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public WebVnpayPayment Payment { get; set; } = null!;
}
