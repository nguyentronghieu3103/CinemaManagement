namespace Cinema.DAL.Entities;

public sealed class PosVnpayPayment : IVnpayAttempt
{
    public int OrderId { get; set; }
    public Guid AttemptId { get; set; }
    public int? MemberId { get; set; }
    public int? MemberRewardId { get; set; }
    public decimal FreeTicketDiscount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public decimal Amount { get; set; }
    public string SeatsJson { get; set; } = string.Empty;
    public string State { get; set; } = "Waiting";
    public bool Cancelled { get; set; }
    public string? GatewayReference { get; set; }
}
