namespace Cinema.Shared.DTOs;

public sealed record PosOpenShift(string TerminalCode, string ShiftLabel, decimal OpeningCash, string? Note);
public sealed record PosShiftCount(int Denomination, int Quantity);
public sealed record PosShiftHandover(IReadOnlyList<PosShiftCount> Counts, string? Note);
public sealed record PosShiftReview(long Version, bool Approved, string? Note);

public sealed record PosShiftRow(int Id, string Code, string Employee, string Terminal, string Label,
    DateOnly WorkDate, DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt, string Status,
    decimal? Difference, string? ReviewNote)
{
    public bool NeedsRecount => Status == "Closed" && !string.IsNullOrWhiteSpace(ReviewNote);
    public bool CanReview => Status == "Closed" && !NeedsRecount;
}

public sealed record PosShiftDetail(PosShiftRow Shift, decimal OpeningCash, decimal CashSales, decimal CashRefunds,
    decimal GrossSales, decimal BankSales, int Orders, int Tickets, int CancelledTickets, decimal? CountedCash,
    string? ClosingNote, string? ReviewedBy, DateTimeOffset? ReviewedAt, IReadOnlyList<PosShiftCount> Counts,
    long Version)
{
    public decimal ExpectedCash => OpeningCash + CashSales - CashRefunds;
}

public sealed record PosShiftOverview(PosShiftDetail? Current, IReadOnlyList<PosShiftRow> History);
public sealed record PosShiftMovement(DateTimeOffset Time, string OrderCode, string Kind, string? Method, decimal Amount);
public sealed record PosShiftReviewDetail(PosShiftDetail Detail, IReadOnlyList<PosShiftMovement> RecentMovements);
