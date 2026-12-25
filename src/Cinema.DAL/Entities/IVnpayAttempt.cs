namespace Cinema.DAL.Entities;

/// <summary>Phần giống nhau của một lượt trả VNPAY tại quầy và trên web.</summary>
public interface IVnpayAttempt
{
    int OrderId { get; }
    decimal Amount { get; }
    string State { get; set; }
    DateTime ExpiresAtUtc { get; set; }
}
