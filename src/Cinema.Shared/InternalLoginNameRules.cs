using System.Text.RegularExpressions;

namespace Cinema.Shared;

public static class InternalLoginNameRules
{
    public const string ErrorMessage = "Nhập 3–50 ký tự: chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.";

    public static bool IsValid(string? value) => value is not null &&
        Regex.IsMatch(value.Trim(), @"\A[A-Za-z0-9._-]{3,50}\z");
}
