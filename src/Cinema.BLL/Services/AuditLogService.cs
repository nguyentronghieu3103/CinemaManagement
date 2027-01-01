using Cinema.DAL.Data;
using Cinema.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>Đọc nhật ký hoạt động. Việc ghi nhật ký nằm ở từng nghiệp vụ.</summary>
public sealed class AuditLogService(CinemaDbContext db)
{
    /// <summary>Nhật ký lọc theo loại thao tác, khoảng ngày (giờ Việt Nam) và người thực hiện (tên hoặc tài khoản).</summary>
    public async Task<ManagerAuditPage> ListAsync(string? action, DateOnly? from, DateOnly? to, string? user, int page, int size,
        CancellationToken ct)
    {
        if (from > to)
            throw BusinessRuleException.Invalid("invalid_date_range", "\"Từ ngày\" phải trước hoặc bằng \"Đến ngày\".");
        page = Math.Clamp(page, 1, 100000);
        size = Math.Clamp(size, 1, 100);
        var logs = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(action))
            logs = logs.Where(x => x.ActionCode == action);
        if (from is { } first && first > DateOnly.MinValue)
        {
            DateTime since = ReportService.ToUtc(first);
            logs = logs.Where(x => x.OccurredAtUtc >= since);
        }
        if (to is { } last && last < DateOnly.MaxValue)
        {
            DateTime until = ReportService.ToUtc(last.AddDays(1));
            logs = logs.Where(x => x.OccurredAtUtc < until);
        }
        if (!string.IsNullOrWhiteSpace(user))
        {
            string name = user.Trim();
            logs = logs.Where(x => x.ActorUser != null && (x.ActorUser.LoginName.Contains(name) || x.ActorUser.DisplayName.Contains(name)));
        }
        int total = await logs.CountAsync(ct);
        var rows = await logs.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.AuditLogId)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new ManagerAuditRow(x.AuditLogId, new DateTimeOffset(x.OccurredAtUtc, TimeSpan.Zero),
                x.ActorUser == null ? null : x.ActorUser.LoginName, x.ActionCode, x.EntityType, x.EntityKey, x.DetailsJson,
                x.ActorUser == null ? null : x.ActorUser.DisplayName)).ToListAsync(ct);
        return new(rows, total, page, size);
    }
}
