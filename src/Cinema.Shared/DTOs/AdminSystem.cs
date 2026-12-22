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

// ---- Bảo trì dữ liệu ----
/// <summary>Severity: Ok | Warning | Error. CanFix = "Dọn dẹp" sẽ xử lý được hạng mục này.</summary>
public sealed record AdminIntegrityCheck(string Key, string Name, int Count, string Severity, string Description,
    bool CanFix);

public sealed record AdminIntegrityReport(DateTimeOffset CheckedAt, decimal DatabaseSizeMb,
    IReadOnlyList<AdminIntegrityCheck> Items);

public sealed record AdminCleanupResult(int ReleasedSeatHolds, int CancelledStaleOrders);
