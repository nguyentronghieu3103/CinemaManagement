namespace Cinema.Shared.DTOs;

/// <summary>ScreenType chỉ có 2D/3D vì CSDL chưa có cột cho IMAX.</summary>
public sealed record ManagerAuditoriumRow(int Id, string Code, string Name, string ScreenType, bool Supports3D,
    int Rows, int Columns, int Seats, int Standard, int Vip, int Sweetbox, int Locked, bool IsActive, bool HasShowtimes);

public sealed record ManagerSeat(int SeatId, string Code, int Row, int Column, int ColumnSpan, string SeatType,
    bool IsActive);

public sealed record ManagerSeatMap(int AuditoriumId, string Name, string ScreenType, int Rows, int Columns,
    IReadOnlyList<ManagerSeat> Seats);

/// <summary>IsActive = false nghĩa là ghế hỏng/khóa, POS không bán được.</summary>
public sealed record ManagerSeatChange(int SeatId, string SeatType, bool IsActive);

public sealed record ManagerSeatEdit(int Row, int Column, string SeatType, bool IsActive);

public sealed record ManagerSeatMapInput(IReadOnlyList<ManagerSeatChange>? Seats,
    IReadOnlyList<ManagerSeatEdit>? Edits = null, IReadOnlyList<ManagerSeat>? OriginalSeats = null,
    IReadOnlyList<int>? RefundOrderIds = null, string? LockReason = null);

/// <summary>Hóa đơn có vé ở ghế sắp bị khóa. SkipReason khác null nghĩa là không tạo khoản hoàn cho hóa đơn này.</summary>
public sealed record ManagerSeatLockImpact(int OrderId, string OrderCode, string Tickets, string Seats, string Movie,
    DateTimeOffset StartsAt, string? Customer, decimal RefundAmount, string? SkipReason);

/// <summary>
/// Tạo phòng mới và sinh ghế tự động: hàng A.., cột 01..; các hàng từ VipFromRow đến VipToRow là VIP (0 = không có),
/// SweetboxRows hàng cuối là ghế đôi (mỗi ghế chiếm 2 cột). Code để trống thì server tự sinh (P01, P02…).
/// </summary>
public sealed record ManagerAuditoriumInput(string? Code, string Name, bool Supports3D, short Rows, short Columns,
    short VipFromRow, short VipToRow, short SweetboxRows);

/// <summary>Rows, Columns chỉ đổi được khi phòng chưa từng có suất chiếu; để null thì giữ nguyên.</summary>
public sealed record ManagerAuditoriumUpdateInput(string Name, bool Supports3D, bool IsActive, short? Rows = null, short? Columns = null);
