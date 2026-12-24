using System.ComponentModel.DataAnnotations;

namespace Cinema.Shared.DTOs;

public sealed record InternalLoginRequest(
    [Required, StringLength(100)] string LoginName,
    [Required, StringLength(1024)] string Password);

/// <summary>Tiêu đề gắn vào yêu cầu tự làm mới của WinForms: không tính là "đang dùng" nên không gia hạn phiên.</summary>
public static class InternalSession
{
    public const string BackgroundHeader = "X-Cinema-Background";
}

public sealed record InternalUser(
    int UserAccountId,
    string DisplayName,
    string RoleCode);
public sealed record InternalLoginResponse(int UserAccountId, string DisplayName, string RoleCode, bool MustChangePassword);
public sealed record InternalChangePasswordRequest([Required, StringLength(1024)] string CurrentPassword, [Required, StringLength(128, MinimumLength = 12)] string NewPassword);
