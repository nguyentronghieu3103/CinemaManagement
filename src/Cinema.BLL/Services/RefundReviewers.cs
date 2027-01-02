using Cinema.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

/// <summary>
/// Ai được duyệt khoản hoàn: không phải người tạo khoản, và tài khoản không do người tạo khoản nắm đăng nhập.
/// Người vừa tạo, đặt lại mật khẩu hoặc đổi email của một tài khoản có thể tự đăng nhập tài khoản đó để duyệt hộ mình.
/// </summary>
internal static class RefundReviewers
{
    private const string AccountIdPrefix = "{\"accountId\":";
    private const string EmailChange = "\"field\":\"Email\"";
    private static readonly string[] CredentialActions = ["AccountCreated", "PasswordReset", "AccountUpdated"];

    internal const string OwnRequest = "Bạn đã tạo khoản này, cần Quản lý khác duyệt.";

    internal const string LinkedAccount =
        "Người tạo khoản này đã tạo, đặt lại mật khẩu hoặc đổi email tài khoản của bạn, nên cần Quản lý khác duyệt.";

    /// <summary>Lý do <paramref name="reviewer"/> không được duyệt khoản của <paramref name="requester"/>; null nếu được duyệt.</summary>
    internal static string? Block(int requester, int reviewer, IReadOnlySet<int> credentialHolders) =>
        requester == reviewer ? OwnRequest : credentialHolders.Contains(requester) ? LinkedAccount : null;

    /// <summary>
    /// Những người khác đang có thể đăng nhập tài khoản này, đọc từ nhật ký. Lần đặt lại mật khẩu sau thay cho các lần trước.
    /// </summary>
    internal static async Task<HashSet<int>> CredentialHoldersAsync(CinemaDbContext db, int accountId, CancellationToken ct)
    {
        string? login = await db.UserAccounts.Where(user => user.UserAccountId == accountId)
            .Select(user => user.LoginName).SingleOrDefaultAsync(ct);
        string withChanges = $"{AccountIdPrefix}{accountId},", idOnly = $"{AccountIdPrefix}{accountId}}}";
        // Nhật ký cũ chưa ghi mã tài khoản nên phải tìm theo tên đăng nhập.
        var logs = await db.AuditLogs.AsNoTracking()
            .Where(log => log.EntityType == "UserAccount" && log.ActorUserId != null && log.ActorUserId != accountId &&
                CredentialActions.Contains(log.ActionCode) &&
                (log.DetailsJson.StartsWith(withChanges) || log.DetailsJson == idOnly ||
                 log.EntityKey == login && (log.DetailsJson == null || !log.DetailsJson.StartsWith(AccountIdPrefix))))
            .OrderBy(log => log.AuditLogId)
            .Select(log => new { Actor = log.ActorUserId!.Value, log.ActionCode, log.DetailsJson }).ToListAsync(ct);

        HashSet<int> holders = [];
        foreach (var log in logs)
        {
            if (log.ActionCode != "AccountUpdated")
                holders.Clear();
            else if (log.DetailsJson?.Contains(EmailChange) != true)
                continue;
            holders.Add(log.Actor);
        }
        return holders;
    }

    /// <summary>Còn Quản lý nào khác đang hoạt động được duyệt khoản hoàn do <paramref name="requester"/> tạo không.</summary>
    internal static async Task<bool> AnyForAsync(CinemaDbContext db, int requester, CancellationToken ct)
    {
        var managers = await db.UserAccounts.Where(user => user.UserAccountId != requester && user.IsActive && user.RoleCode == "Manager")
            .Select(user => user.UserAccountId).ToListAsync(ct);
        foreach (int manager in managers)
            if (!(await CredentialHoldersAsync(db, manager, ct)).Contains(requester))
                return true;
        return false;
    }
}
