namespace Cinema.Shared.DTOs;

public sealed record AdminAccountRow(int Id, string LoginName, string DisplayName, string? Email, string? Phone,
    string? EmployeeCode, string Role, bool IsActive, bool MustChangePassword, DateTimeOffset CreatedAt);
public sealed record AdminAccountPage(IReadOnlyList<AdminAccountRow> Items, int Total, int Page, int Size);
public sealed record AdminAccountInput(string LoginName, string DisplayName, string? Email, string? Phone,
    string? EmployeeCode, string Role, string? InitialPassword, string? LoadedDisplayName = null);
public sealed record AdminAccountStatusInput(bool IsActive);
/// <summary>Ca chưa xong: đang mở, hoặc đã bị yêu cầu đếm lại quỹ (NeedsRecount).</summary>
public sealed record AdminOpenShift(string Code, string Terminal, string Employee, bool NeedsRecount);
/// <summary>Việc đang dở của một nhân viên, để cảnh báo trước khi khóa tài khoản.</summary>
public sealed record AdminAccountWork(IReadOnlyList<AdminOpenShift> Shifts, bool HasPendingOrder);
public sealed record AdminPasswordResetInput(string CurrentPassword, string NewPassword, bool MustChangePassword = true);
public sealed record AdminPermission(string Feature, string Action);
public sealed record AdminPermissions(string Role, IReadOnlyList<AdminPermission> Items);
public sealed record AdminPermissionsInput(IReadOnlyList<AdminPermission> Items);
public sealed record AdminCinemaSettings(string CinemaName, string Address, string? Hotline, TimeOnly OpensAtLocal,
    TimeOnly ClosesAtLocal, short SeatHoldMinutes, short SalesCutoffMinutes, short RefundCutoffMinutes,
    decimal FixedRefundFee, short GateOpensBeforeMinutes, short GateClosesAfterStartMinutes, bool CloseGateEarly = false);
public sealed record AdminAuditRow(long Id, DateTimeOffset OccurredAt, string? Actor, string Action, string EntityType,
    string EntityKey, string? Details, string? ActorName);
public sealed record AdminAuditPage(IReadOnlyList<AdminAuditRow> Items, int Total, int Page, int Size);
