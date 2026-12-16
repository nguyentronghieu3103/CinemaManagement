using System.Security.Cryptography;

namespace Cinema.Shared;

public static class OrderTicketQr
{
    // A single legacy ticket cannot be promoted to a pass for the entire group.
    public static string Create(IEnumerable<Guid> tokens)
    {
        var ids = tokens.Order().ToArray();
        if (ids.Length == 1)
            return ids[0].ToString("N");
        var digest = SHA256.HashData(ids.SelectMany(id => id.ToByteArray()).ToArray());
        return $"G:{ids.First():N}:{Convert.ToHexString(digest.AsSpan(0, 16))}".ToUpperInvariant();
    }
}
