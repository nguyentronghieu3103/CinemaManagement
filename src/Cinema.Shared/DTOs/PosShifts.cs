namespace Cinema.Shared.DTOs;

public sealed record PosOpenShift(string TerminalCode, string ShiftLabel, decimal OpeningCash, string? Note);
/// <summary>Sửa quỹ đầu ca nhập nhầm, chỉ khi ca chưa thu hoặc chi tiền mặt lần nào.</summary>
public sealed record PosOpeningCash(decimal OpeningCash);
public sealed record PosShiftCount(int Denomination, int Quantity);
public sealed record PosShiftHandover(IReadOnlyList<PosShiftCount> Counts, string? Note);
public sealed record PosShiftReview(long Version, bool Approved, string? Note);

/// <summary>Quản lý đóng ca thay nhân viên. ExpectedCash là tiền mặt phải có mà Quản lý đã thấy khi kiểm đếm.</summary>
public sealed record PosShiftCloseOnBehalf(long Version, decimal ExpectedCash, IReadOnlyList<PosShiftCount> Counts, string? Reason);

public sealed record PosShiftRow(int Id, string Code, string Employee, string Terminal, string Label,
    DateOnly WorkDate, DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt, string Status,
    decimal? Difference, string? ReviewNote, string? ClosedOnBehalfBy = null,
    TimeOnly? ScheduledStartLocal = null, TimeOnly? ScheduledEndLocal = null)
{
    public bool NeedsRecount => Status == "Closed" && !string.IsNullOrWhiteSpace(ReviewNote);
    public bool CanReview => Status == "Closed" && !NeedsRecount;
    public bool CanCloseOnBehalf => Status == "Open" || NeedsRecount;
}

public sealed record PosShiftDetail(PosShiftRow Shift, decimal OpeningCash, decimal CashSales, decimal CashRefunds,
    decimal GrossSales, decimal BankSales, int Orders, int Tickets, int CancelledTickets, decimal? CountedCash,
    string? ClosingNote, string? ReviewedBy, DateTimeOffset? ReviewedAt, IReadOnlyList<PosShiftCount> Counts,
    long Version)
{
    public decimal ExpectedCash => OpeningCash + CashSales - CashRefunds;
    public bool CanEditOpeningCash => Shift.Status == "Open" && CashSales == 0 && CashRefunds == 0;
}

public sealed record PosShiftOverview(PosShiftDetail? Current, IReadOnlyList<PosShiftRow> History);
public sealed record PosShiftMovement(DateTimeOffset Time, string OrderCode, string Kind, string? Method, decimal Amount);
public sealed record PosShiftReviewDetail(PosShiftDetail Detail, IReadOnlyList<PosShiftMovement> RecentMovements);
