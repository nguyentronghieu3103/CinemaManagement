using System.Security.Cryptography;
using System.Text;

namespace Cinema.BLL.Services;

public sealed class PasswordResetOtpKey
{
    private readonly byte[]? key;

    public PasswordResetOtpKey(string? encodedKey)
    {
        Span<byte> buffer = stackalloc byte[32];
        if (encodedKey is not null &&
            Convert.TryFromBase64String(encodedKey, buffer, out int length) && length == buffer.Length)
        {
            key = buffer.ToArray();
        }

        CryptographicOperations.ZeroMemory(buffer);
    }

    public bool IsConfigured => key is not null;

    internal byte[] Compute(Guid challengeId, string otp) => HMACSHA256.HashData(
        key ?? throw new InvalidOperationException("The password reset key is not configured."),
        Encoding.ASCII.GetBytes($"{challengeId:N}:{otp}"));
}
