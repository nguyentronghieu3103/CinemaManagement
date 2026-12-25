namespace Cinema.DAL.Entities;

public sealed class WebVnpayPayment : IVnpayAttempt
{
    public Guid AttemptId { get; set; }
    public int OrderId { get; set; }
    public int? AddOnOrderId { get; set; }
    public string Purpose { get; set; } = "Booking";
    public string State { get; set; } = "Waiting";
    public decimal Amount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string RequestJson { get; set; } = "";
    public string QuoteJson { get; set; } = "";
    public long BookingPoints { get; set; }
    public string? BookingVoucherCode { get; set; }
    public int? BookingMemberRewardId { get; set; }
    public string? GatewayReference { get; set; }
}
