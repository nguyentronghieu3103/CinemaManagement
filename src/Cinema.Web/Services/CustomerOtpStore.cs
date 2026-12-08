using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Cinema.Web.Services;

public sealed class CustomerOtpStore
{
    private sealed record Entry(string CodeHash, DateTime ExpiresAtUtc, DateTime IssuedAtUtc, int FailedAttempts);

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);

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

    public (bool Ok, string? Error) VerifyAndConsume(string purpose, string email, string? otp)
    {
        string key = BuildKey(purpose, email);
        string cleaned = (otp ?? string.Empty).Trim();
        if (cleaned.Length != 6 || !cleaned.All(char.IsDigit))
            return (false, "Mã OTP phải gồm đúng 6 chữ số.");

        if (!_entries.TryGetValue(key, out var entry))
            return (false, "Chưa có mã OTP hợp lệ cho email này. Vui lòng bấm Gửi OTP.");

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
            _entries[key] = entry with { FailedAttempts = entry.FailedAttempts + 1 };
            return (false, "Mã OTP chưa chính xác. Vui lòng kiểm tra lại.");
        }

        _entries.TryRemove(key, out _);
        return (true, null);
    }

    private static string BuildKey(string purpose, string email) =>
        $"{purpose.Trim().ToLowerInvariant()}:{email.Trim().ToLowerInvariant()}";

    private static string Hash(string key, string otp) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{key}:{otp}")));
}
