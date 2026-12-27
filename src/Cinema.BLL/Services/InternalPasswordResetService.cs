using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using Cinema.DAL.Data;
using Cinema.DAL.Entities;
using Cinema.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cinema.BLL.Services;

public sealed class InternalPasswordResetService(
    CinemaDbContext db,
    IPasswordHasher<UserAccount> passwordHasher,
    PasswordResetOtpKey otpKey)
{
    private const int MaxAttempts = 5;
    private const int MaxRequestsPerHour = 5;

    public async Task<(string Recipient, string Otp)?> IssueAsync(string email, CancellationToken ct)
    {
        var account = await EligibleAccounts().AsNoTracking()
            .SingleOrDefaultAsync(user => user.Email == email, ct);
        if (account is null)
            return null;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var challenge = await LockChallengeAsync(account.UserAccountId, ct);
        var now = DateTime.UtcNow;
        if (challenge is null)
        {
            challenge = new InternalPasswordResetOtp { UserAccountId = account.UserAccountId };
            db.InternalPasswordResetOtps.Add(challenge);
        }
        else if (challenge.IssuedAtUtc.AddMinutes(1) > now)
        {
            return null;
        }

        if (challenge.RequestWindowStartedAtUtc is not { } windowStart || windowStart.AddHours(1) <= now)
        {
            challenge.RequestWindowStartedAtUtc = now;
            challenge.RequestsInWindow = 0;
        }

        if (challenge.RequestsInWindow >= MaxRequestsPerHour)
            return null;

        var otp = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        challenge.ChallengeId = Guid.NewGuid();
        challenge.EmailAtIssue = account.Email;
        challenge.OtpMac = otpKey.Compute(challenge.ChallengeId, otp);
        challenge.IssuedAtUtc = now;
        challenge.ExpiresAtUtc = now.AddMinutes(10);
        challenge.FailedAttempts = 0;
        challenge.ConsumedAtUtc = null;
        challenge.ResetTokenHash = null;
        challenge.ResetTokenExpiresAtUtc = null;
        challenge.ResetCompletedAtUtc = null;
        challenge.RequestsInWindow++;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (account.Email, otp);
    }

    public async Task<string?> VerifyAsync(string email, string otp, CancellationToken ct)
    {
        var account = await EligibleAccounts().AsNoTracking()
            .SingleOrDefaultAsync(user => user.Email == email, ct);
        if (account is null)
            return null;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var challenge = await LockChallengeAsync(account.UserAccountId, ct);
        var now = DateTime.UtcNow;
        if (challenge is null || challenge.ConsumedAtUtc is not null ||
            challenge.ExpiresAtUtc <= now || challenge.FailedAttempts >= MaxAttempts ||
            !string.Equals(challenge.EmailAtIssue, account.Email, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var actualMac = otpKey.Compute(challenge.ChallengeId, otp);
        if (!CryptographicOperations.FixedTimeEquals(actualMac, challenge.OtpMac))
        {
            challenge.FailedAttempts++;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return null;
        }

        var token = RandomNumberGenerator.GetBytes(32);
        challenge.ConsumedAtUtc = now;
        challenge.ResetTokenHash = SHA256.HashData(token);
        challenge.ResetTokenExpiresAtUtc = now.AddMinutes(5);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Convert.ToHexString(token);
    }

    public async Task<bool> CompleteAsync(string token, string newPassword, CancellationToken ct)
    {
        if (!InternalPasswordRules.IsValid(newPassword))
            throw BusinessRuleException.Invalid("weak_password", InternalPasswordRules.ErrorMessage);

        var tokenHash = SHA256.HashData(Convert.FromHexString(token));

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var challenge = await db.InternalPasswordResetOtps.FromSqlInterpolated($"""
            SELECT * FROM dbo.InternalPasswordResetOtps WITH (UPDLOCK, HOLDLOCK)
            WHERE ResetTokenHash = {tokenHash}
            """).SingleOrDefaultAsync(ct);
        var now = DateTime.UtcNow;
        if (challenge is null || challenge.ResetCompletedAtUtc is not null ||
            challenge.ResetTokenExpiresAtUtc is not { } expiration || expiration <= now)
        {
            return false;
        }

        var account = await EligibleAccounts()
            .SingleOrDefaultAsync(user => user.UserAccountId == challenge.UserAccountId, ct);
        if (account is null || !string.Equals(challenge.EmailAtIssue, account.Email, StringComparison.OrdinalIgnoreCase))
            return false;

        account.PasswordHash = passwordHasher.HashPassword(account, newPassword);
        account.EmailVerifiedAtUtc ??= now;
        account.MustChangePassword = false;
        account.CredentialVersion++;
        challenge.ResetCompletedAtUtc = now;
        challenge.ResetTokenHash = null;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private IQueryable<UserAccount> EligibleAccounts() => db.UserAccounts.Where(user =>
        user.IsActive && user.Email != null &&
        (user.RoleCode == "Employee" || user.RoleCode == "Manager" || user.RoleCode == "Admin"));

    private Task<InternalPasswordResetOtp?> LockChallengeAsync(int userAccountId, CancellationToken ct) =>
        db.InternalPasswordResetOtps.FromSqlInterpolated($"""
            SELECT * FROM dbo.InternalPasswordResetOtps WITH (UPDLOCK, HOLDLOCK)
            WHERE UserAccountId = {userAccountId}
            """).SingleOrDefaultAsync(ct);
}
