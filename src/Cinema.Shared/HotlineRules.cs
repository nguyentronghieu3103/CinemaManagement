using System.Text.RegularExpressions;

namespace Cinema.Shared;

public static class HotlineRules
{
    private static readonly Regex Allowed = new(@"^\+?[0-9][0-9 .\-]*$", RegexOptions.Compiled);

    public const int MaxLength = 24;
    public const string ErrorMessage = "Hotline cần 8 đến 15 chữ số, có thể có dấu cách, dấu chấm, gạch ngang và dấu + ở đầu (ví dụ: 1900 8888).";

    /// <summary>Được để trống. Hotline giữ nguyên như đã lưu thì không kiểm tra lại, để vẫn sửa được phần cấu hình khác.</summary>
    public static bool IsValid(string? value, string? saved = null)
    {
        string text = value?.Trim() ?? string.Empty;
        return text.Length == 0 || text == saved?.Trim() ||
            (text.Length <= MaxLength && Allowed.IsMatch(text) && text.Count(char.IsAsciiDigit) is >= 8 and <= 15);
    }
}
