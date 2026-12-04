using System.ComponentModel.DataAnnotations;

namespace Cinema.Shared.DTOs;

public sealed record InternalLoginRequest(
    [Required, StringLength(100)] string LoginName,
    [Required, StringLength(1024)] string Password);

public sealed record InternalUser(
    int UserAccountId,
    string DisplayName,
    string RoleCode);