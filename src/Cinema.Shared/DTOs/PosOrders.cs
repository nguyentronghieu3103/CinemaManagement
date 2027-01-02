namespace Cinema.Shared.DTOs;

public sealed record PosOrderQuery(string? Search = null, DateOnly? Date = null,
    string? Payment = null, string? Status = null, int Page = 1);

public sealed record PosOrderRow(int Id, string Code, DateTimeOffset CreatedAt, string? Customer,
    string? Movie, int TicketCount, decimal Total, string? Payment, string Status, string? RefundStatus,
    decimal? PayoutDue = null, string? AddOnToCode = null);

public sealed record PosOrderPage(int Page, int PageCount, int Total, IReadOnlyList<PosOrderRow> Orders,
    int AwaitingPayout = 0);

public sealed record PosOrderTicket(string Code, Guid Qr, string Seat, string SeatType, decimal FacePrice,
    decimal Paid, bool CheckedIn, bool Cancelled);

public sealed record PosOrderProduct(string Name, int Quantity, decimal UnitPrice, decimal Total, bool Fulfilled);

public sealed record PosRefundQuote(bool Allowed, string Detail, DateTimeOffset? RequestUntil,
    decimal Fee, decimal Amount);

/// <summary>ReviewBlock: lý do người đang xem hàng chờ không được duyệt khoản này, null nếu được duyệt.</summary>
public sealed record PosRefundSummary(int Id, int OrderId, string Code, string OrderCode, string Status,
    int RequestedBy, string Requester, DateTimeOffset RequestedAt, string Reason, string? Note,
    string? Reviewer, DateTimeOffset? ReviewedAt, string? ReviewNote,
    decimal Paid, decimal Fee, decimal Amount, string? Payment, DateTimeOffset? ShowtimeStartsAt,
    string? Processor, DateTimeOffset? ProcessedAt, string? BankReference,
    bool NeedsPayoutReconciliation = false, int? PriorRefundId = null, decimal PriorPaidAmount = 0,
    bool IsDisruption = false, bool IsCounterMistake = false, IReadOnlyList<PosRefundAddOn>? AddOns = null,
    string? ReviewBlock = null);

/// <summary>Bắp nước mua thêm trên web, được duyệt hoặc từ chối cùng khoản hoàn vé.</summary>
public sealed record PosRefundAddOn(string OrderCode, string Products, decimal Amount);

public sealed record PosOrderDetail(PosOrderRow Order, string? Phone, string Cashier, string? Terminal,
    DateTimeOffset? PaidAt, string? Auditorium, DateTimeOffset? ShowtimeStartsAt,
    decimal Subtotal, decimal Discount, decimal? Received, decimal? Change,
    IReadOnlyList<PosOrderTicket> Tickets, IReadOnlyList<PosOrderProduct> Products,
    PosRefundQuote Quote, PosRefundSummary? Refund, bool CanSettle, string? SettlementBlock,
    bool CanDeliver, bool IsDemo, PosRefundQuote? MistakeQuote = null);

public sealed record PosRefundInput(string? Reason, string? Note, decimal? ExpectedFee = null);
public sealed record PosRefundReview(bool Approve, string? Note);
/// <summary>Khoản hoàn do rạp gây ra mà người đang đăng nhập được duyệt cùng lúc.</summary>
public sealed record PosRefundPick(int Id, decimal Amount);
public sealed record PosRefundBatch(IReadOnlyList<int>? Ids);
public sealed record PosRefundBatchFailure(int Id, string OrderCode, string Reason);
public sealed record PosRefundBatchResult(int Approved, IReadOnlyList<PosRefundBatchFailure> Failures);
public sealed record PosRefundPayout(int RefundId, string? BankReference, bool ConfirmedPriorPayout = false);
public sealed record PosRefundQueue(int Page, int PageCount, int Total, IReadOnlyList<PosRefundSummary> Requests);

/// <summary>Quầy bán nhầm: gửi yêu cầu ngay sau khi thanh toán thì khách không mất phí và không bị chặn theo hạn hoàn vé.</summary>
public static class PosCounterMistake
{
    public const int WindowMinutes = 15;
    public const string WrongShowtime = "Bán nhầm suất";
    public const string WrongSeat = "Chọn nhầm ghế";

    public static bool IsReason(string? reason) => reason is WrongShowtime or WrongSeat;
}

public static class PosRefundStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Expired = "Expired";
    public const string Refunded = "Refunded";
}
