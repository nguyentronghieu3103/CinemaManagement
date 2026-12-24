using System.Security.Claims;
using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Web.Authorization;

/// <summary>Áp ma trận quyền của Nhân viên lên các API POS (bán vé, soát vé, thành viên, hoàn vé, ca làm).</summary>
public sealed class EmployeePermissionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CinemaDbContext db)
    {
        if (!context.Request.Path.StartsWithSegments("/api/internal/pos", out var rest) ||
            !context.User.IsInRole("Employee") || context.User.IsInRole("Manager") || context.User.IsInRole("Admin"))
        {
            await next(context);
            return;
        }

        var (feature, action) = Resolve(rest.Value ?? "", context.Request.Method);
        if (feature is not null && !await db.RolePermissions.AsNoTracking()
                .AnyAsync(p => p.RoleCode == "Employee" && p.FeatureCode == feature && p.ActionCode == action,
                    context.RequestAborted) &&
            !(IsOwnShift(rest.Value ?? "") && await HasUnfinishedShiftAsync(context, db)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                status = 403, code = "permission_denied",
                detail = "Tài khoản của bạn chưa được Admin cấp quyền cho chức năng này."
            }, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
            return;
        }

        await next(context);
    }

    /// <summary>Xem ca của mình và bàn giao. Controller chỉ trả ca thuộc về người đang đăng nhập.</summary>
    private static bool IsOwnShift(string rest)
    {
        string[] parts = rest.ToLowerInvariant().Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts is ["shifts", "my"] or ["shifts", _, "handover"];
    }

    /// <summary>Ca đang mở hoặc Quản lý yêu cầu đếm lại: vẫn phải bàn giao được dù vừa bị tắt quyền ca.</summary>
    private static async Task<bool> HasUnfinishedShiftAsync(HttpContext context, CinemaDbContext db) =>
        int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId) &&
        await db.Shifts.AsNoTracking().AnyAsync(shift => shift.EmployeeUserId == userId &&
            (shift.Status == "Open" || shift.Status == "Closed" && shift.ReviewNote != null), context.RequestAborted);

    internal static (string? Feature, string Action) Resolve(string rest, string method)
    {
        string[] parts = rest.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return (null, "View");
        bool read = HttpMethods.IsGet(method) || HttpMethods.IsHead(method);
        string write = read ? "View" : "Create";
        return parts[0].ToLowerInvariant() switch
        {
            "showtimes" or "concessions" => ("sales", write),
            "orders" when parts.Length >= 3 && parts[2] is "refunds" or "refund-payout" => ("refunds", write),
            "orders" => ("sales", write),
            "refunds" => ("refunds", write),
            "check-in" => ("checkin", write),
            "members" => ("members", read ? "View" : HttpMethods.IsPut(method) ? "Edit" : "Create"),
            "shifts" => ("shifts", read ? "View" : parts.Length >= 2 && parts[1] == "open" ? "Create" : "Edit"),
            _ => (null, "View")
        };
    }
}
