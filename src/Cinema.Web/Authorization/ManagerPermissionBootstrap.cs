using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Authorization;

public sealed class ManagerPermissionBootstrap(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CinemaDbContext>();
        if (await db.RolePermissions.AnyAsync(x => x.RoleCode == "Manager", ct) ||
            await db.AuditLogs.AnyAsync(log => log.ActionCode == "PermissionsUpdated" &&
                log.EntityType == "Role" && log.EntityKey == "Manager", ct)) return;

        string[] grants = ["reports:View", "reports:Export", "movies:View", "movies:Edit",
            "auditoriums:View", "auditoriums:Edit", "showtimes:View", "showtimes:Create", "showtimes:Edit",
            "inventory:View", "inventory:Create", "inventory:Edit", "inventory:Delete",
            "members:View", "members:Create", "members:Edit"];
        db.RolePermissions.AddRange(grants.Select(grant =>
        {
            var pair = grant.Split(':');
            return new RolePermission { RoleCode = "Manager", FeatureCode = pair[0], ActionCode = pair[1], UpdatedAtUtc = DateTime.UtcNow };
        }));
        await db.SaveChangesAsync(ct);
    }
    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
