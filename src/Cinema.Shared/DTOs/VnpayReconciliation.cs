namespace Cinema.Shared.DTOs;

public sealed record VnpayReviewItem(Guid AttemptId, string Channel, string OrderCode, decimal Amount,
    string State, string? GatewayReference, DateTime ExpiresAtUtc, string? Customer, string? Phone, string? Showtime);

/// <summary>Reference chỉ bắt buộc khi Refunded, vì chưa thu tiền thì không có giao dịch nào để lấy mã.</summary>
public sealed record VnpayReviewResolution(bool Refunded, string Reference, string Note);

public sealed record LegacyWebPaymentReview(int OrderId, string OrderCode, decimal Amount,
    string? RecordedReference, DateTime? PaidAtUtc);

public sealed record LegacyWebPaymentResolution(bool PaymentVerified, string Reference, string Note);
