using Cinema.BLL.Services;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Authorization;

/// <summary>
/// Khi server khởi động: tạo các bảng bổ sung nếu CSDL chưa có (nhà phát hành, ca làm mẫu, quầy bán)
/// và cấp quyền mặc định cho Nhân viên nếu chưa từng phân quyền.
/// </summary>
public sealed class AdminSchemaBootstrap(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CinemaDbContext>();
        await db.Database.ExecuteSqlRawAsync(AdminSchema.EnsureTablesSql, ct);

        string[] employeeFeatures = PermissionCatalog.Employee.Select(feature => feature.Code).ToArray();
        if (await db.RolePermissions.AnyAsync(p => p.RoleCode == "Employee" && employeeFeatures.Contains(p.FeatureCode), ct) ||
            await db.AuditLogs.AnyAsync(log => log.ActionCode == "PermissionsUpdated" &&
                log.EntityType == "Role" && log.EntityKey == "Employee", ct))
            return;
        db.RolePermissions.AddRange(PermissionCatalog.Employee.SelectMany(feature => feature.Actions.Select(action =>
            new RolePermission
            {
                RoleCode = "Employee", FeatureCode = feature.Code, ActionCode = action, UpdatedAtUtc = DateTime.UtcNow
            })));
        await db.SaveChangesAsync(ct);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
