namespace Cinema.Shared;

/// <summary>
/// Danh mục chức năng và thao tác được phân quyền theo vai trò. Mã chức năng khớp với đoạn đường dẫn API
/// (api/internal/manager/{feature} cho Quản lý; nhóm API POS cho Nhân viên).
/// </summary>
public static class PermissionCatalog
{
    public const string View = "View";
    public const string Create = "Create";
    public const string Edit = "Edit";
    public const string Delete = "Delete";
    public const string Export = "Export";

    public static readonly IReadOnlyList<string> Actions = new[] { View, Create, Edit, Delete, Export };

    public sealed record Feature(string Code, string Label, IReadOnlyList<string> Actions);

    public static readonly IReadOnlyList<Feature> Manager = new Feature[]
    {
        new("reports", "Báo cáo & Dashboard", new[] { View, Export }),
        new("movies", "Phim (trạng thái chiếu)", new[] { View, Edit }),
        new("auditoriums", "Phòng chiếu & sơ đồ ghế", new[] { View, Edit }),
        new("showtimes", "Lịch chiếu & giá vé", new[] { View, Create, Edit }),
        new("inventory", "Bắp nước & kho", new[] { View, Create, Edit, Delete }),
        new("members", "Thành viên & khách", new[] { View, Create, Edit })
    };

    public static readonly IReadOnlyList<Feature> Employee = new Feature[]
    {
        new("sales", "Bán vé & bắp nước", new[] { View, Create }),
        new("checkin", "Soát vé", new[] { View, Create }),
        new("members", "Thành viên", new[] { View, Create, Edit }),
        new("refunds", "Yêu cầu hoàn vé", new[] { View, Create }),
        new("shifts", "Mở & bàn giao ca", new[] { View, Create, Edit })
    };

    public static IReadOnlyList<Feature> ForRole(string role) => role == "Employee" ? Employee : Manager;
}
