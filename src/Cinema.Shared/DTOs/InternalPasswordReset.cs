using System.ComponentModel.DataAnnotations;

namespace Cinema.Shared.DTOs;

public sealed record InternalPasswordResetRequest(
    [Required, EmailAddress, StringLength(254)] string Email);

public sealed record InternalPasswordResetVerification(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, RegularExpression("^[0-9]{6}$")] string Otp);

public sealed record InternalPasswordResetGrant(string ResetToken);

public sealed record InternalPasswordResetCompletion(
    [Required, RegularExpression("^[0-9A-Fa-f]{64}$")] string ResetToken,
    [Required, StringLength(128, MinimumLength = 12)] string NewPassword);
