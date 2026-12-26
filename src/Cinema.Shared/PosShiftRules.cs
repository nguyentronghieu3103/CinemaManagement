namespace Cinema.Shared;

/// <summary>Quy tắc ca bán dùng chung cho form và server.</summary>
public static class PosShiftRules
{
    public const decimal MaxOpeningCash = 100_000_000m;
    public const string OpeningCashError = "Quỹ đầu ca phải là số nguyên từ 0 đến 100.000.000 đ. Hãy kiểm tra lại số 0.";
    public const string TerminalCodeError = "Mã quầy chỉ gồm chữ không dấu, số, '-' hoặc '_' (tối đa 24 ký tự).";

    public static bool IsValidOpeningCash(decimal value) =>
        value is >= 0 and <= MaxOpeningCash && value == decimal.Truncate(value);

    /// <summary>Kiểm tra mã đã bỏ khoảng trắng hai đầu và đổi sang chữ in hoa.</summary>
    public static bool IsValidTerminalCode(string code) => code.Length is >= 1 and <= 24 &&
        code.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c is '-' or '_');
}
