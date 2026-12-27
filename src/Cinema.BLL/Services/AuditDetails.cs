using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Cinema.BLL.Services;

/// <summary>Một giá trị bị đổi, ghi sẵn dạng chữ để Admin đọc được trong nhật ký.</summary>
internal sealed record AuditChange(string Field, string? Before, string? After);

/// <summary>Phần chi tiết của nhật ký: giá trị trước và sau của từng mục đã đổi.</summary>
internal static class AuditDetails
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>So từng mục theo tên và chỉ giữ mục có giá trị khác nhau.</summary>
    internal static List<AuditChange> Diff(IEnumerable<(string Field, object? Value)> before,
        IEnumerable<(string Field, object? Value)> after)
    {
        var old = before.ToDictionary(item => item.Field, item => Text(item.Value));
        var current = after.ToDictionary(item => item.Field, item => Text(item.Value));
        return old.Keys.Union(current.Keys)
            .Select(field => new AuditChange(field, old.GetValueOrDefault(field), current.GetValueOrDefault(field)))
            .Where(change => change.Before != change.After).ToList();
    }

    internal static string Json(object details) => JsonSerializer.Serialize(details, Options);

    private static string? Text(object? value) => value switch
    {
        null or "" => null,
        bool flag => flag ? "Có" : "Không",
        decimal amount => amount.ToString("#,##0", Vi),
        TimeOnly time => time.ToString("HH:mm", Vi),
        _ => Convert.ToString(value, Vi)
    };
}
