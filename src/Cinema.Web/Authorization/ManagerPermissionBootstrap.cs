using Cinema.BLL.Services;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Authorization;

/// <summary>Cấp quyền mặc định cho Quản lý nếu chưa từng phân quyền, và cấp một lần hai quyền duyệt cho dữ liệu cũ.</summary>
public sealed class ManagerPermissionBootstrap(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CinemaDbContext>();
        if (!await db.RolePermissions.AnyAsync(x => x.RoleCode == "Manager", ct) &&
            !await db.AuditLogs.AnyAsync(log => log.ActionCode == "PermissionsUpdated" &&
                log.EntityType == "Role" && log.EntityKey == "Manager", ct))
        {
            db.RolePermissions.AddRange(PermissionCatalog.Manager.SelectMany(feature => feature.Actions.Select(action =>
                new RolePermission
                {
                    RoleCode = "Manager", FeatureCode = feature.Code, ActionCode = action, UpdatedAtUtc = DateTime.UtcNow
                })));
            await db.SaveChangesAsync(ct);
        }
        await db.Database.ExecuteSqlRawAsync(AdminSchema.GrantManagerApprovalsSql, ct);
    }
    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
