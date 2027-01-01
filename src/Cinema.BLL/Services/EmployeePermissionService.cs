using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Quyền của vai trò Nhân viên. Quản lý luôn có toàn quyền nên không nằm trong bảng phân quyền.</summary>
public sealed class EmployeePermissionService(CinemaDbContext db)
{
    private const string Role = "Employee";

    public async Task<EmployeePermissions> GetAsync(CancellationToken ct) =>
        new(await db.RolePermissions.AsNoTracking().Where(permission => permission.RoleCode == Role)
            .Select(permission => new FeaturePermission(permission.FeatureCode, permission.ActionCode)).ToListAsync(ct));

    public async Task ReplaceAsync(int actor, EmployeePermissionsInput input, CancellationToken ct)
    {
        if (input?.Items is null || input.Items.Any(item => item is null || !PermissionCatalog.Employee.Any(feature =>
                feature.Code == item.Feature && feature.Actions.Contains(item.Action))))
            throw BusinessRuleException.Invalid("invalid_permission", "Quyền không hợp lệ.");

        // Không được xem thì không được làm thao tác nào khác của chức năng đó.
        var viewable = input.Items.Where(item => item.Action == PermissionCatalog.View).Select(item => item.Feature).ToHashSet();
        var items = PermissionCatalog.WithRequired(input.Items.Where(item => viewable.Contains(item.Feature)).Distinct().ToList()).ToList();
        var old = await db.RolePermissions.Where(permission => permission.RoleCode == Role).ToListAsync(ct);
        var before = Snapshot(old.Select(permission => new FeaturePermission(permission.FeatureCode, permission.ActionCode)));
        DateTime now = DateTime.UtcNow;
        db.RolePermissions.RemoveRange(old);
        db.RolePermissions.AddRange(items.Select(item => new RolePermission
        {
            RoleCode = Role, FeatureCode = item.Feature, ActionCode = item.Action, UpdatedByUserId = actor, UpdatedAtUtc = now
        }));
        db.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actor, OccurredAtUtc = now, ActionCode = "PermissionsUpdated", EntityType = "Role", EntityKey = Role,
            DetailsJson = AuditDetails.Json(new { changes = AuditDetails.Diff(before, Snapshot(items)) })
        });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Mỗi chức năng một dòng, liệt kê các thao tác được phép bằng tiếng Việt.</summary>
    private static (string, object?)[] Snapshot(IEnumerable<FeaturePermission> items) =>
        items.GroupBy(item => item.Feature).Select(group => (
            PermissionCatalog.Employee.FirstOrDefault(feature => feature.Code == group.Key)?.Label ?? group.Key,
            (object?)string.Join(", ", group.Select(item => item.Action)
                .OrderBy(action => PermissionCatalog.Actions.ToList().IndexOf(action)).Select(PermissionCatalog.ActionLabel)))).ToArray();
}
