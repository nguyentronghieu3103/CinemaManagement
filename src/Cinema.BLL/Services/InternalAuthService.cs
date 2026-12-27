using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class InternalAuthService(
    CinemaDbContext db,
    IPasswordHasher<UserAccount> passwordHasher)
{
    public async Task ChangePasswordAsync(int userId, string current, string next, CancellationToken ct)
    {
        if (!InternalPasswordRules.IsValid(next))
            throw BusinessRuleException.Invalid("weak_password", InternalPasswordRules.ErrorMessage);
        var account = await db.UserAccounts.SingleOrDefaultAsync(x => x.UserAccountId == userId, ct)
            ?? throw BusinessRuleException.NotFound("account_not_found", "Không tìm thấy tài khoản.");
        if (passwordHasher.VerifyHashedPassword(account, account.PasswordHash, current) == PasswordVerificationResult.Failed)
            throw BusinessRuleException.Invalid("invalid_password", "Mật khẩu hiện tại không đúng.");
        if (current == next) throw BusinessRuleException.Invalid("password_reused", "Mật khẩu mới phải khác mật khẩu hiện tại.");
        account.PasswordHash = passwordHasher.HashPassword(account, next); account.MustChangePassword = false; account.CredentialVersion++; await db.SaveChangesAsync(ct);
    }
    public async Task<(InternalUser? User, bool MustChangePassword, int CredentialVersion)> AuthenticateAsync(
        InternalLoginRequest input,
        CancellationToken cancellationToken)
    {
        var loginName = input.LoginName.Trim();

        var account = await db.UserAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.LoginName == loginName, cancellationToken);

        if (account is null || !account.IsActive ||
            account.RoleCode is not ("Employee" or "Manager" or "Admin"))
        {
            return (null, false, 0);
        }

        var verification = passwordHasher.VerifyHashedPassword(
            account, account.PasswordHash, input.Password);

        if (verification == PasswordVerificationResult.Failed)
            return (null, false, 0);

        if (account.MustChangePassword)
            return (new InternalUser(account.UserAccountId, account.DisplayName, account.RoleCode), true,
                account.CredentialVersion);

        return (new InternalUser(
            account.UserAccountId,
            account.DisplayName,
            account.RoleCode), false, account.CredentialVersion);
    }

    public Task<bool> IsSessionValidAsync(
        int userId, string role, int credentialVersion, CancellationToken cancellationToken, bool allowMustChange = false)
    {
        return db.UserAccounts.AnyAsync(
            x => x.UserAccountId == userId &&
                 x.IsActive &&
                 (allowMustChange || !x.MustChangePassword) &&
                 x.RoleCode == role &&
                 x.CredentialVersion == credentialVersion,
            cancellationToken);
    }
}
