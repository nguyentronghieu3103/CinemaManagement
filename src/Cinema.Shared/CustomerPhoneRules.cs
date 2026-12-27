using System.Text.RegularExpressions;

namespace Cinema.Shared;

public static class CustomerPhoneRules
{
    private static readonly Regex MobileNumber = new(@"^0[35789][0-9]{8}$", RegexOptions.Compiled);

    public const string InvalidNumberMessage = "Số điện thoại phải có 10 chữ số, bắt đầu bằng 03, 05, 07, 08 hoặc 09.";
    public const string MissingNumberMessage = "Không được để trống số điện thoại của khách.";

    public static bool IsValid(string? phone) => phone is not null && MobileNumber.IsMatch(phone);
}
