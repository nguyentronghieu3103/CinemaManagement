namespace Cinema.Shared.DTOs;

public sealed record VnpayReviewItem(Guid AttemptId, string Channel, string OrderCode, decimal Amount,
    string State, string? GatewayReference, DateTime ExpiresAtUtc, string? Customer, string? Phone, string? Showtime);

/// <summary>Trạng thái giao dịch VNPAY để Nhân viên trả lời khách. Chỉ xem, đối soát vẫn do Admin làm.</summary>
public sealed record PosVnpayLookupItem(string Channel, string OrderCode, DateTimeOffset CreatedAt, string? Customer,
    string? Phone, string? Showtime, decimal Amount, string State, string? GatewayReference, string Detail);

public static class PosVnpayLookupState
{
    public const string Paid = "Paid";
    public const string Waiting = "Waiting";
    public const string AwaitingAdmin = "AwaitingAdmin";
    public const string Refunded = "Refunded";
    public const string NotCharged = "NotCharged";
}

/// <summary>Reference chỉ bắt buộc khi Refunded, vì chưa thu tiền thì không có giao dịch nào để lấy mã.</summary>
public sealed record VnpayReviewResolution(bool Refunded, string Reference, string Note);

public sealed record LegacyWebPaymentReview(int OrderId, string OrderCode, decimal Amount,
    string? RecordedReference, DateTime? PaidAtUtc);

public sealed record LegacyWebPaymentResolution(bool PaymentVerified, string Reference, string Note);
