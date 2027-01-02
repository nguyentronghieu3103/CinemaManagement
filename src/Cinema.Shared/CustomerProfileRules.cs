using System.Text.RegularExpressions;

namespace Cinema.Shared;

/// <summary>Quy tắc họ tên, email, ngày sinh của khách, dùng chung cho web, quầy và Quản lý.</summary>
public static class CustomerProfileRules
{
    public const int NameMaxLength = 120;
    public const int EmailMaxLength = 254;

    public const string NameMessage = "Họ tên phải từ 2 đến 120 ký tự.";
    public const string EmailRequiredMessage = "Vui lòng nhập email của khách hàng.";
    public const string EmailMessage = "Email không đúng định dạng (ví dụ: ten@domain.vn), tối đa 254 ký tự.";
    public const string BirthDateMessage = "Ngày sinh phải từ hôm nay trở về trước và không quá 120 năm.";

    private static readonly Regex EmailPattern = new(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$", RegexOptions.Compiled);

    public static DateOnly LatestBirthDate => CinemaLocalTime.DateOf(DateTime.UtcNow);
    public static DateOnly EarliestBirthDate => LatestBirthDate.AddYears(-120);

    public static bool IsNameValid(string? name) => name?.Trim().Length is >= 2 and <= NameMaxLength;

    public static bool IsEmailValid(string? email) =>
        email is { Length: <= EmailMaxLength } && EmailPattern.IsMatch(email);

    public static bool IsBirthDateValid(DateOnly? date) =>
        date is null || (date <= LatestBirthDate && date >= EarliestBirthDate);
}
