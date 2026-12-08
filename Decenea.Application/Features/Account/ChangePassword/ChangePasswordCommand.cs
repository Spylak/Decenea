using FastEndpoints;

namespace Decenea.Application.Features.Account.ChangePassword;

public record ChangePasswordCommand(string UserId, string CurrentPassword, string NewPassword) : ICommand<ErrorOr<Success>>;
