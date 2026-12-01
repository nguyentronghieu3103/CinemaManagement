namespace Cinema.DAL.Entities;

public sealed class InternalPasswordResetOtp
{
    public int UserAccountId { get; set; }
    public Guid ChallengeId { get; set; }
    public string? EmailAtIssue { get; set; }
    public byte[] OtpMac { get; set; } = [];
    public DateTime IssuedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public byte FailedAttempts { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public byte[]? ResetTokenHash { get; set; }
    public DateTime? ResetTokenExpiresAtUtc { get; set; }
    public DateTime? ResetCompletedAtUtc { get; set; }
    public DateTime? RequestWindowStartedAtUtc { get; set; }
    public byte RequestsInWindow { get; set; }
}
