using System.Security.Claims;
using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Authorization;

/// <summary>Applies the role/feature/action matrix to Manager API calls. Admin remains the bootstrap role.</summary>
public sealed class ManagerPermissionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CinemaDbContext db)
    {
        if (!context.Request.Path.StartsWithSegments("/api/internal/manager") ||
            !context.User.IsInRole("Manager") || context.User.IsInRole("Admin"))
        {
            await next(context);
            return;
        }

        var feature = context.Request.Path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries)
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
            await context.Response.WriteAsJsonAsync(new { status = 403, code = "permission_denied", detail = "Bạn không có quyền thực hiện thao tác này." });
            return;
        }

        await next(context);
    }
}
