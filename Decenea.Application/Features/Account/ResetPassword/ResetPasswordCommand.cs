using FastEndpoints;

namespace Decenea.Application.Features.Account.ResetPassword;

public record ResetPasswordCommand(string UserId, string Token, string NewPassword) : ICommand<ErrorOr<Success>>;
