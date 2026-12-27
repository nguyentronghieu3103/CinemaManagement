namespace Cinema.Shared.DTOs;

/// <summary>Ca làm mẫu do Quản lý tạo; Nhân viên chọn khi mở ca. Id = 0 khi thêm mới.</summary>
public sealed record PosShiftTemplate(int Id, string Label, TimeOnly StartLocal, TimeOnly EndLocal, bool IsActive);

/// <summary>Quầy bán do Quản lý tạo; Nhân viên chọn khi mở ca. Id = 0 khi thêm mới.</summary>
public sealed record PosTerminal(int Id, string Code, string Name, bool IsActive);

public sealed record PosShiftOptions(IReadOnlyList<PosShiftTemplate> Templates, IReadOnlyList<PosTerminal> Terminals,
    bool TemplatesConfigured = false, bool TerminalsConfigured = false);
