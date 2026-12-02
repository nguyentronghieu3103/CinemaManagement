namespace Cinema.Shared.DTOs;

public static class PosCheckInGate
{
    public const int OpensBeforeMinutes = 20;

    public static bool IsOpen(DateTimeOffset now, DateTimeOffset startsAt, DateTimeOffset endsAt) =>
        now >= startsAt.AddMinutes(-OpensBeforeMinutes) && now < endsAt;
}

public sealed record PosCheckInSession(int ShowtimeId, int AuditoriumId, string AuditoriumName,
    string MovieTitle, string AgeRating, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    int SoldCount, int AdmittedCount);

public static class PosTicketScanStatus
{
    public const string Valid = "Valid";
    public const string Admitted = "Admitted";
    public const string NotFound = "NotFound";
    public const string WrongShowtime = "WrongShowtime";
    public const string AlreadyUsed = "AlreadyUsed";
    public const string Cancelled = "Cancelled";
    public const string RefundHeld = "RefundHeld";
    public const string NotInWindow = "NotInWindow";
}

public sealed record PosTicketScanRequest(string? Code);

public sealed record PosTicketScanResult(string Status, string Detail, string? SeatCode,
    long? VerificationId, PosCheckInSession Session);

public enum PosScanHistoryFilter { All, Admitted, Rejected }

public sealed record PosScanHistoryEntry(DateTimeOffset ScannedAt, string? TicketCode,
    string? SeatCode, string? SeatType, string EmployeeName, string Status, string? Detail);

public sealed record PosScanHistoryPage(PosCheckInSession Session, int RejectedCount,
    int Page, int PageCount, int TotalEntries, IReadOnlyList<PosScanHistoryEntry> Entries);
