namespace Cinema.BLL.Services;

/// <summary>Lỗi nghiệp vụ có mã ổn định để API trả về ProblemDetails cho WinForms.</summary>
public sealed class BusinessRuleException(string code, string message, int status = 409) : Exception(message)
{
    public string Code { get; } = code;
    public int Status { get; } = status;

    public static BusinessRuleException NotFound(string code, string message) => new(code, message, 404);

    public static BusinessRuleException Invalid(string code, string message) => new(code, message, 400);
}
