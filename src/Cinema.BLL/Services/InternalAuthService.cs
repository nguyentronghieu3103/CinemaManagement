using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class InternalAuthService(
    CinemaDbContext db,
    IPasswordHasher<UserAccount> passwordHasher)
{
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
            return (null, true, 0);

        return (new InternalUser(
            account.UserAccountId,
            account.DisplayName,
            account.RoleCode), false, account.CredentialVersion);
    }

    public Task<bool> IsSessionValidAsync(
        int userId, string role, int credentialVersion, CancellationToken cancellationToken)
    {
        return db.UserAccounts.AnyAsync(
            x => x.UserAccountId == userId &&
                 x.IsActive &&
                 !x.MustChangePassword &&
                 x.RoleCode == role &&
                 x.CredentialVersion == credentialVersion,
            cancellationToken);
    }
}
