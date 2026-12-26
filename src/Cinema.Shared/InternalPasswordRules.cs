namespace Cinema.Shared;

/// <summary>Quy tắc mật khẩu của tài khoản nội bộ. Khách hàng trên web dùng quy tắc riêng.</summary>
public static class InternalPasswordRules
{
    public const string ErrorMessage = "Mật khẩu phải từ 12–128 ký tự, có chữ hoa, chữ thường và chữ số.";

    public static bool IsValid(string? password) => password is { Length: >= 12 and <= 128 } &&
        password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit);
}
