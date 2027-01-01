namespace Cinema.Shared.DTOs;

// ---- Nhật ký hoạt động ----
public sealed record ManagerAuditRow(long Id, DateTimeOffset OccurredAt, string? Actor, string Action, string EntityType,
    string EntityKey, string? Details, string? ActorName);
public sealed record ManagerAuditPage(IReadOnlyList<ManagerAuditRow> Items, int Total, int Page, int Size);

// ---- Nhật ký lỗi ----
public sealed record ManagerErrorLogRow(long Id, DateTimeOffset OccurredAt, string Level, string Category, string Message,
    string? Exception, string? RequestPath);

public sealed record ManagerErrorLogPage(IReadOnlyList<ManagerErrorLogRow> Items, int Total);
