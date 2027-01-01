using Cinema.Shared.DTOs;

namespace Cinema.Shared;

/// <summary>
/// Chức năng và thao tác Quản lý bật hoặc tắt cho vai trò Nhân viên. Mã chức năng khớp với nhóm API POS
/// (xem EmployeePermissionMiddleware). Quản lý luôn có toàn quyền nên không có trong danh mục này.
/// </summary>
public static class PermissionCatalog
{
    public const string View = "View";
    public const string Create = "Create";
    public const string Edit = "Edit";

    public static readonly IReadOnlyList<string> Actions = new[] { View, Create, Edit };

    public static string ActionLabel(string action) => action switch
    {
        View => "Xem",
        Create => "Thêm",
        Edit => "Sửa",
        _ => action
    };

    public sealed record Feature(string Code, string Label, IReadOnlyList<string> Actions);

    public static readonly IReadOnlyList<Feature> Employee = new Feature[]
    {
        new("sales", "Bán vé & bắp nước", new[] { View, Create }),
        new("checkin", "Soát vé", new[] { View, Create }),
        new("members", "Thành viên", new[] { View, Create, Edit }),
        new("refunds", "Yêu cầu hoàn vé", new[] { View, Create }),
        new("shifts", "Mở & bàn giao ca", new[] { View, Create, Edit })
    };

    /// <summary>Các chức năng của Nhân viên thu hoặc chi tiền, nên phải có ca đang mở.</summary>
    public static readonly IReadOnlyList<string> NeedsShift = new[] { "sales", "refunds" };

    /// <summary>Bán vé và chi hoàn tiền phải có ca đang mở, nên hai quyền này của Nhân viên luôn đi kèm đủ quyền "Mở & bàn giao ca".</summary>
    public static IEnumerable<FeaturePermission> WithRequired(IReadOnlyCollection<FeaturePermission> items) =>
        NeedsShift.Any(feature => items.Contains(new(feature, Create)))
            ? items.Union(Employee.Single(feature => feature.Code == "shifts").Actions.Select(action => new FeaturePermission("shifts", action)))
            : items;
}
