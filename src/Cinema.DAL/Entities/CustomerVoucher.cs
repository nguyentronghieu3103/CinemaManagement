namespace Cinema.DAL.Entities;

public sealed class CustomerVoucher
{
    public string Code { get; set; } = "";
    public int MemberId { get; set; }
    public string RewardCode { get; set; } = "";
    public int? UsedByOrderId { get; set; }
}
