using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Cinema.Web.Services;

public sealed class CustomerOtpStore
{
    private sealed record Entry(string CodeHash, DateTime ExpiresAtUtc, DateTime IssuedAtUtc, int FailedAttempts);
    private sealed record ResetTokenEntry(string TokenHash, DateTime ExpiresAtUtc);

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ResetTokenEntry> _resetTokens = new(StringComparer.OrdinalIgnoreCase);

    public (bool Ok, string? Otp, string? Error) Issue(string purpose, string email)
    {
        string key = BuildKey(purpose, email);
        DateTime now = DateTime.UtcNow;

        if (_entries.TryGetValue(key, out var existing) && (now - existing.IssuedAtUtc).TotalSeconds < 60)
        {
            int waitSec = Math.Max(1, 60 - (int)(now - existing.IssuedAtUtc).TotalSeconds);
            return (false, null, $"Vui lòng chờ {waitSec} giây trước khi gửi lại mã OTP.");
        }

        string otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _entries[key] = new Entry(Hash(key, otp), now.AddMinutes(5), now, 0);
        return (true, otp, null);
    }

    public void Revoke(string purpose, string email)
    {
        _entries.TryRemove(BuildKey(purpose, email), out _);
    }

    public (bool Ok, string? Error) VerifyAndConsume(string purpose, string email, string? otp)
    {
        var check = Verify(purpose, email, otp);
        if (check.Ok)
            Revoke(purpose, email);
        return check;
    }

    /// <summary>Kiểm tra mã mà chưa dùng mất, cho thao tác cần nhiều mã. Lưu xong thì gọi Revoke.</summary>
    public (bool Ok, string? Error) Verify(string purpose, string email, string? otp)
    {
        string key = BuildKey(purpose, email);
        string cleaned = (otp ?? string.Empty).Trim();
        if (cleaned.Length != 6 || !cleaned.All(char.IsDigit))
            return (false, "Mã OTP phải gồm đúng 6 chữ số.");

        if (!_entries.TryGetValue(key, out var entry))
            return (false, "Chưa có mã OTP hợp lệ hoặc mã đã được sử dụng. Vui lòng gửi lại mã OTP.");

        if (DateTime.UtcNow > entry.ExpiresAtUtc)
        {
            _entries.TryRemove(key, out _);
            return (false, "Mã OTP đã hết hạn (5 phút). Vui lòng bấm gửi lại mã mới.");
        }

        if (entry.FailedAttempts >= 5)
        {
            _entries.TryRemove(key, out _);
            return (false, "Bạn đã nhập sai OTP quá 5 lần. Vui lòng yêu cầu mã mới.");
        }

        string candidateHash = Hash(key, cleaned);
        bool matched = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(entry.CodeHash),
            Encoding.UTF8.GetBytes(candidateHash));

        if (!matched)
        {
            int nextAttempts = entry.FailedAttempts + 1;
            if (nextAttempts >= 5)
            {
                _entries.TryRemove(key, out _);
                return (false, "Bạn đã nhập sai OTP quá 5 lần. Vui lòng yêu cầu mã mới.");
            }
            _entries[key] = entry with { FailedAttempts = nextAttempts };
            return (false, $"Mã OTP chưa chính xác (còn {5 - nextAttempts} lần thử).");
        }

        return (true, null);
    }

    public (bool Ok, string? ResetToken, string? Error) VerifyAndIssueResetToken(string email, string? otp)
    {
        var check = VerifyAndConsume("reset", email, otp);
        if (!check.Ok)
            return (false, null, check.Error);

        string normalizedEmail = email.Trim().ToLowerInvariant();
        string rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        string tokenHash = Hash($"reset-token:{normalizedEmail}", rawToken);
        _resetTokens[normalizedEmail] = new ResetTokenEntry(tokenHash, DateTime.UtcNow.AddMinutes(10));
        return (true, rawToken, null);
    }

    public (bool Ok, string? Error) ConsumeResetToken(string email, string? resetToken)
    {
        string normalizedEmail = email.Trim().ToLowerInvariant();
        string cleaned = (resetToken ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(cleaned))
            return (false, "Phiên xác thực OTP không hợp lệ. Vui lòng xác thực lại OTP.");

        if (!_resetTokens.TryGetValue(normalizedEmail, out var entry))
            return (false, "Phiên đặt lại mật khẩu đã hết hạn hoặc đã sử dụng. Vui lòng thực hiện lại từ đầu.");

        if (DateTime.UtcNow > entry.ExpiresAtUtc)
        {
            _resetTokens.TryRemove(normalizedEmail, out _);
            return (false, "Phiên đặt lại mật khẩu đã hết hạn (10 phút). Vui lòng xác thực OTP mới.");
        }

        string candidateHash = Hash($"reset-token:{normalizedEmail}", cleaned);
        bool matched = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(entry.TokenHash),
            Encoding.UTF8.GetBytes(candidateHash));

        if (!matched)
            return (false, "Phiên đặt lại mật khẩu không khớp. Vui lòng xác thực lại OTP.");

        _resetTokens.TryRemove(normalizedEmail, out _);
        return (true, null);
    }

    public static string MaskEmail(string email)
    {
        string trimmed = (email ?? string.Empty).Trim();
        int at = trimmed.IndexOf('@');
        if (at <= 1) return trimmed;
        string local = trimmed[..at];
        string domain = trimmed[at..];
        if (local.Length <= 3)
            return $"{local[0]}***{domain}";
        return $"{local[..2]}***{local[^1]}{domain}";
    }

    private static string BuildKey(string purpose, string email) =>
        $"{purpose.Trim().ToLowerInvariant()}:{email.Trim().ToLowerInvariant()}";

    private static string Hash(string key, string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{key}:{secret}")));
}
