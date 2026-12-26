namespace Cinema.Shared.DTOs;

public static class PosCheckInGate
{
    public static bool IsOpen(DateTimeOffset now, PosCheckInSession session) =>
        now >= session.GateOpensAt && now < session.GateClosesAt;
}

public sealed record PosCheckInSession(int ShowtimeId, int AuditoriumId, string AuditoriumName,
    string MovieTitle, string AgeRating, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    int SoldCount, int AdmittedCount, DateTimeOffset GateOpensAt, DateTimeOffset GateClosesAt);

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

    /// <summary>Lượt đã qua cổng nhưng nhân viên đã hoàn tác. Chỉ dùng khi hiển thị nhật ký.</summary>
    public const string Undone = "Undone";
}

public sealed record PosTicketScanRequest(string? Code);

/// <summary>Các vé trong nhóm vào cổng lượt này. Để trống nghĩa là mọi vé của lượt quét.</summary>
public sealed record PosCheckInConfirmation(IReadOnlyList<int>? TicketIds);

public sealed record PosGroupSeat(int TicketId, string SeatCode);

/// <param name="GroupSeats">Các ghế chưa vào của mã nhóm, để nhân viên chọn ghế nào vào.</param>
/// <param name="AdmittedScanIds">Các lượt vừa xác nhận, dùng khi cần hoàn tác.</param>
public sealed record PosTicketScanResult(string Status, string Detail, string? SeatCode,
    long? VerificationId, PosCheckInSession Session, IReadOnlyList<PosGroupSeat>? GroupSeats = null,
    IReadOnlyList<long>? AdmittedScanIds = null);

public sealed record PosCheckInUndoRequest(IReadOnlyList<long>? ScanIds, string? Reason);

public static class PosCheckInUndo
{
    public const int WindowMinutes = 5;
    public const int MaxReasonLength = 200;
}

public enum PosScanHistoryFilter { All, Admitted, Rejected }

public sealed record PosScanHistoryEntry(DateTimeOffset ScannedAt, string? TicketCode,
    string? SeatCode, string? SeatType, string EmployeeName, string Status, string? Detail,
    long ScanId = 0, bool CanUndo = false);

public sealed record PosScanHistoryPage(PosCheckInSession Session, int RejectedCount,
    int Page, int PageCount, int TotalEntries, IReadOnlyList<PosScanHistoryEntry> Entries);
