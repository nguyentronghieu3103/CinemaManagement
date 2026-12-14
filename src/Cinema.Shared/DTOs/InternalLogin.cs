using System.ComponentModel.DataAnnotations;

namespace Cinema.Shared.DTOs;

public sealed record InternalLoginRequest(
    [Required, StringLength(100)] string LoginName,
    [Required, StringLength(1024)] string Password);

public sealed record InternalUser(
    int UserAccountId,
    string DisplayName,
    string RoleCode);
public sealed record InternalLoginResponse(int UserAccountId, string DisplayName, string RoleCode, bool MustChangePassword);
public sealed record InternalChangePasswordRequest([Required, StringLength(1024)] string CurrentPassword, [Required, StringLength(128, MinimumLength = 12)] string NewPassword);
