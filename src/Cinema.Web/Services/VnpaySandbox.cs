using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Cinema.BLL.Services;
using Cinema.Shared;

namespace Cinema.Web.Services;

public sealed class VnpaySandbox(IConfiguration configuration)
{
    private const string PayUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
    private readonly string merchant = configuration["Vnpay:TmnCode"]?.Trim() ?? "";
    private readonly string secret = configuration["Vnpay:HashSecret"]?.Trim() ?? "";
    private readonly string returnUrl = configuration["Vnpay:ReturnUrl"]?.Trim() ?? "";

    public bool IsConfigured => merchant.Length == 8 && merchant.All(char.IsAsciiLetterOrDigit) &&
        secret.Length > 0 && returnUrl.Length <= 255 &&
        Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        !uri.IsLoopback && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0;

    public string BuildCheckoutUrl(PosVnpayCheckout checkout, IPAddress? remoteAddress)
    {
        string clientIp = remoteAddress is null || IPAddress.IsLoopback(remoteAddress) ? "127.0.0.1" :
            (remoteAddress.IsIPv4MappedToIPv6 ? remoteAddress.MapToIPv4() : remoteAddress).ToString();
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = merchant,
            ["vnp_Amount"] = (checkout.Amount * 100).ToString("0", CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = VnpayDate(checkout.CreatedAtUtc),
            ["vnp_ExpireDate"] = VnpayDate(checkout.ExpiresAtUtc),
            ["vnp_CurrCode"] = "VND",
            ["vnp_IpAddr"] = clientIp,
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = $"Thanh toan don {checkout.OrderCode.Replace("-", "", StringComparison.Ordinal)}",
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = returnUrl,
            ["vnp_TxnRef"] = checkout.AttemptId.ToString("N")
        };

        string query = CanonicalQuery(parameters);
        string checksum = Convert.ToHexStringLower(Sign(query));
        return $"{PayUrl}?{query}&vnp_SecureHash={checksum}";
    }

    public PosVnpayNotification? ReadNotification(IQueryCollection query)
    {
        if (!IsConfigured)
            return null;

        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in query)
        {
            if (!pair.Key.StartsWith("vnp_", StringComparison.Ordinal))
                continue;
            if (pair.Value.Count != 1)
                return null;
            if (pair.Value[0] is { Length: > 0 } value)
                parameters.Add(pair.Key, value);
        }

        if (!parameters.Remove("vnp_SecureHash", out string? hash) || hash.Length != 128)
            return null;
        parameters.Remove("vnp_SecureHashType");
        Span<byte> received = stackalloc byte[64];
        if (Convert.FromHexString(hash, received, out _, out int written) != System.Buffers.OperationStatus.Done ||
            written != received.Length ||
            !CryptographicOperations.FixedTimeEquals(Sign(CanonicalQuery(parameters)), received))
            return null;

        if (parameters.GetValueOrDefault("vnp_TmnCode") != merchant ||
            !Guid.TryParseExact(parameters.GetValueOrDefault("vnp_TxnRef"), "N", out Guid attemptId) ||
            !long.TryParse(parameters.GetValueOrDefault("vnp_Amount"), NumberStyles.None,
                CultureInfo.InvariantCulture, out long amount) || amount <= 0)
            return null;

        string? response = parameters.GetValueOrDefault("vnp_ResponseCode");
        string? state = parameters.GetValueOrDefault("vnp_TransactionStatus");
        if (response is not { Length: 2 } || state is not { Length: 2 } ||
            !response.All(char.IsAsciiDigit) || !state.All(char.IsAsciiDigit))
            return null;

        var outcome = (response, state) switch
        {
            ("00", "00") => PosVnpayOutcome.Paid,
            ("07", _) or (_, "04" or "07") => PosVnpayOutcome.Review,
            (_, "01" or "05" or "06") => PosVnpayOutcome.Pending,
            _ => PosVnpayOutcome.Failed
        };
        string? transaction = parameters.GetValueOrDefault("vnp_TransactionNo");
        bool validReference = transaction is { Length: >= 1 and <= 15 } &&
            transaction.All(char.IsAsciiDigit) && transaction.Any(character => character != '0');
        if (outcome == PosVnpayOutcome.Paid && !validReference)
            return null;

        return new(attemptId, amount, validReference ? transaction : null, outcome);
    }

    private byte[] Sign(string query) => HMACSHA512.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(query));

    private static string CanonicalQuery(IReadOnlyDictionary<string, string> parameters) =>
        string.Join('&', parameters.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"{WebUtility.UrlEncode(pair.Key)}={WebUtility.UrlEncode(pair.Value)}"));

    private static string VnpayDate(DateTimeOffset value) =>
        value.ToOffset(CinemaLocalTime.Offset).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
}
