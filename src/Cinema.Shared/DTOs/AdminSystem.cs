namespace Cinema.Shared.DTOs;

/// <summary>Xác thực lại bằng mật khẩu của chính Admin trước thao tác nhạy cảm (phục hồi CSDL, dọn dữ liệu).</summary>
public sealed record AdminReauthInput(string Password);

// ---- Hệ thống & API ngoài ----
/// <summary>State: Ok | Error | NotConfigured | NotIntegrated.</summary>
public sealed record AdminIntegrationStatus(string Key, string Name, string State, string Detail);

public sealed record AdminSystemStatus(DateTimeOffset CheckedAt, string Environment, string? DatabaseName,
    string? DatabaseServer, IReadOnlyList<AdminIntegrationStatus> Items);

// ---- Nhật ký lỗi ----
public sealed record AdminErrorLogRow(long Id, DateTimeOffset OccurredAt, string Level, string Category, string Message,
    string? Exception, string? RequestPath);

public sealed record AdminErrorLogPage(IReadOnlyList<AdminErrorLogRow> Items, int Total);

// ---- Sao lưu & phục hồi ----
public sealed record AdminBackupRow(int Id, string FileName, string FilePath, DateTimeOffset FinishedAt,
    decimal SizeMb, string? CreatedBy, bool FileExists, bool SchemaCompatible = false);

public sealed record AdminBackupOverview(string DatabaseName, string? BackupDirectory, decimal DatabaseSizeMb,
    IReadOnlyList<AdminBackupRow> Items);

/// <summary>Việc đang dở sẽ bị mất nếu phục hồi lúc này. Checked = false khi không đọc được dữ liệu hiện tại.</summary>
public sealed record AdminRestoreCheck(bool Checked, IReadOnlyList<AdminOpenShift> OpenShifts, int PendingOrders);

/// <summary>SkipSafetyBackup: chỉ dùng khi Admin đồng ý phục hồi dù không sao lưu được dữ liệu hiện tại.</summary>
public sealed record AdminRestoreInput(string Password, bool SkipSafetyBackup = false);

/// <summary>SafetyBackup là bản sao lưu app tự tạo ngay trước khi phục hồi.</summary>
public sealed record AdminRestoreResult(string? SafetyBackup);

// ---- Bảo trì dữ liệu ----
/// <summary>Severity: Ok | Warning | Error. CanFix = "Dọn dẹp" sẽ xử lý được hạng mục này.</summary>
public sealed record AdminIntegrityCheck(string Key, string Name, int Count, string Severity, string Description,
    bool CanFix);

public sealed record AdminIntegrityReport(DateTimeOffset CheckedAt, decimal DatabaseSizeMb,
    IReadOnlyList<AdminIntegrityCheck> Items);

/// <summary>Một dòng chi tiết của hạng mục kiểm tra; cột không áp dụng thì để null.</summary>
public sealed record AdminIntegrityDetail(string? OrderCode, string? TicketCode, string? Showtime, string? Customer,
    string Note);

/// <summary>Total là tổng số bản ghi; Items chỉ gồm các dòng đầu nếu quá nhiều.</summary>
public sealed record AdminIntegrityDetails(int Total, IReadOnlyList<AdminIntegrityDetail> Items);

public sealed record AdminMissingRefundResult(int Refunds, decimal Amount);

public sealed record AdminCleanupResult(int ReleasedSeatHolds, int CancelledStaleOrders);
