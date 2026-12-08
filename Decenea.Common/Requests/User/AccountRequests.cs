using Decenea.Common.Enums;

namespace Decenea.Common.Requests.User;

public record VerifyEmailRequest(string UserId, string Token);

public record EmailRequest(string Email);

public record ResetPasswordRequest(string UserId, string Token, string NewPassword);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public class UpdateProfileRequest
{
    public string? Version { get; set; }
    public required string FirstName { get; set; }
    public string MiddleName { get; set; } = string.Empty;
    public required string LastName { get; set; }
    public string? UserName { get; set; }
    public string? PhoneNumber { get; set; }
}

public record ChangeUserRoleRequest(string UserId, UserRole Role);
