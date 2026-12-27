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

/// <summary>Quy tắc nhập khi đối soát, dùng chung cho form và server. Trả về lời báo lỗi, hoặc null khi hợp lệ.</summary>
public static class PaymentReviewRules
{
    public const int MaxReferenceLength = 100;
    public const int MaxNoteLength = 400;

    public static string? ReferenceError(bool refunded, string reference) =>
        refunded && reference.Length == 0 ? "Đã hoàn tiền thì phải nhập mã giao dịch hoàn." : TooLong(reference);

    public static string? LegacyReferenceError(string reference) =>
        reference.Length == 0 ? "Nhập mã giao dịch trên chứng từ đối soát." :
        reference.StartsWith("WEB-", StringComparison.OrdinalIgnoreCase)
            ? "Mã bắt đầu bằng WEB- là mã do hệ thống tự tạo. Nhập mã giao dịch trên chứng từ thực tế." : TooLong(reference);

    public static string? NoteError(string note) =>
        note.Length is < 1 or > MaxNoteLength ? $"Nhập ghi chú đối soát (tối đa {MaxNoteLength} ký tự)." : null;

    private static string? TooLong(string reference) =>
        reference.Length > MaxReferenceLength ? $"Mã đối soát tối đa {MaxReferenceLength} ký tự." : null;
}
