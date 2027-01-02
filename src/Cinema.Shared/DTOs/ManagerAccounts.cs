namespace Cinema.Shared.DTOs;

public sealed record ManagerAccountRow(int Id, string LoginName, string DisplayName, string? Email, string? Phone,
    string? EmployeeCode, string Role, bool IsActive, bool MustChangePassword, DateTimeOffset CreatedAt);
public sealed record ManagerAccountPage(IReadOnlyList<ManagerAccountRow> Items, int Total, int Page, int Size);
public sealed record ManagerAccountInput(string LoginName, string DisplayName, string? Email, string? Phone,
    string? EmployeeCode, string Role, string? InitialPassword, string? LoadedDisplayName = null);
public sealed record ManagerAccountStatusInput(bool IsActive);
/// <summary>Ca chưa xong: đang mở, hoặc đã bị yêu cầu đếm lại quỹ (NeedsRecount).</summary>
public sealed record ManagerOpenShift(string Code, string Terminal, string Employee, bool NeedsRecount);
/// <summary>Việc đang dở của một nhân viên, để cảnh báo trước khi khóa tài khoản.</summary>
public sealed record ManagerAccountWork(IReadOnlyList<ManagerOpenShift> Shifts, bool HasPendingOrder, bool LeavesOneManager);
public sealed record ManagerPasswordResetInput(string CurrentPassword, string NewPassword, bool MustChangePassword = true);

/// <summary>Một thao tác (Xem, Thêm, Sửa) trên một chức năng của Nhân viên.</summary>
public sealed record FeaturePermission(string Feature, string Action);
public sealed record EmployeePermissions(IReadOnlyList<FeaturePermission> Items);
public sealed record EmployeePermissionsInput(IReadOnlyList<FeaturePermission> Items);
