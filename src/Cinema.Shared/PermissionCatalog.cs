using Cinema.Shared.DTOs;

namespace Cinema.Shared;

/// <summary>
/// Danh mục chức năng và thao tác được phân quyền theo vai trò. Mã chức năng khớp với đoạn đường dẫn API
/// (api/internal/manager/{feature} cho Quản lý; nhóm API POS cho Nhân viên và cho hai quyền duyệt của Quản lý).
/// </summary>
public static class PermissionCatalog
{
    public const string View = "View";
    public const string Create = "Create";
    public const string Edit = "Edit";
    public const string Delete = "Delete";
    public const string Export = "Export";
    public const string Approve = "Approve";

    public static readonly IReadOnlyList<string> Actions = new[] { View, Create, Edit, Delete, Export, Approve };

    public static string ActionLabel(string action) => action switch
    {
        View => "Xem",
        Create => "Thêm",
        Edit => "Sửa",
        Delete => "Xóa",
        Export => "Xuất",
        Approve => "Duyệt",
        _ => action
    };

    public sealed record Feature(string Code, string Label, IReadOnlyList<string> Actions);

    public static readonly IReadOnlyList<Feature> Manager = new Feature[]
    {
        new("reports", "Báo cáo & Dashboard", new[] { View, Export }),
        new("movies", "Phim (trạng thái chiếu)", new[] { View, Edit }),
        new("auditoriums", "Phòng chiếu & sơ đồ ghế", new[] { View, Edit }),
        new("showtimes", "Lịch chiếu & giá vé", new[] { View, Create, Edit }),
        new("inventory", "Bắp nước & kho", new[] { View, Create, Edit, Delete }),
        new("members", "Thành viên & khách", new[] { View, Create, Edit }),
        new("refunds", "Duyệt hoàn tiền", new[] { View, Approve }),
        new("shifts", "Duyệt ca (gồm đóng ca hộ)", new[] { View, Approve })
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

    /// <summary>Các chức năng của Nhân viên thu hoặc chi tiền, nên phải có ca đang mở.</summary>
    public static readonly IReadOnlyList<string> NeedsShift = new[] { "sales", "refunds" };

    /// <summary>Bán vé và chi hoàn tiền phải có ca đang mở, nên hai quyền này của Nhân viên luôn đi kèm đủ quyền "Mở & bàn giao ca".</summary>
    public static IEnumerable<AdminPermission> WithRequired(string role, IReadOnlyCollection<AdminPermission> items) =>
        role == "Employee" && NeedsShift.Any(feature => items.Contains(new(feature, Create)))
            ? items.Union(Employee.Single(feature => feature.Code == "shifts").Actions.Select(action => new AdminPermission("shifts", action)))
            : items;
}
