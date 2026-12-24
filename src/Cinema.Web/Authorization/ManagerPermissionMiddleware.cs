using System.Security.Claims;
using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Authorization;

/// <summary>
/// Áp ma trận quyền của Quản lý. Màn hình thành viên của Quản lý đăng ký qua API POS,
/// nên nhóm API đó cũng theo quyền "members" của Quản lý. Admin không bị giới hạn.
/// </summary>
public sealed class ManagerPermissionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CinemaDbContext db)
    {
        bool posMembers = context.Request.Path.StartsWithSegments("/api/internal/pos/members");
        if ((!posMembers && !context.Request.Path.StartsWithSegments("/api/internal/manager")) ||
            !context.User.IsInRole("Manager") || context.User.IsInRole("Admin"))
        {
            await next(context);
            return;
        }

        var feature = posMembers ? "members" : context.Request.Path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Skip(3).FirstOrDefault()?.ToLowerInvariant();
        var action = context.Request.Method switch
        {
            "GET" => "View", "POST" => "Create", "PUT" or "PATCH" => "Edit", "DELETE" => "Delete", _ => null
        };
        if (feature == "reports" && context.Request.Path.Value?.EndsWith("/export", StringComparison.OrdinalIgnoreCase) == true)
            action = "Export";

        if (feature is null || action is null || !await db.RolePermissions.AsNoTracking()
                .AnyAsync(p => p.RoleCode == "Manager" && p.FeatureCode == feature && p.ActionCode == action,
                    context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new { status = 403, code = "permission_denied", detail = "Tài khoản của bạn chưa được Admin cấp quyền cho chức năng này." },
                (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
            return;
        }

        await next(context);
    }
}
