namespace Cinema.Shared.DTOs;

public sealed record VnpayReviewItem(Guid AttemptId, string Channel, string OrderCode, decimal Amount,
    string State, string? GatewayReference, DateTime ExpiresAtUtc);

public sealed record VnpayReviewResolution(bool Refunded, string Reference, string Note);

public sealed record LegacyWebPaymentReview(int OrderId, string OrderCode, decimal Amount,
    string? RecordedReference, DateTime? PaidAtUtc);

public sealed record LegacyWebPaymentResolution(bool PaymentVerified, string Reference, string Note);
