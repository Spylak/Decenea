using FastEndpoints;

namespace Decenea.Application.Features.Account.ForgotPassword;

public record ForgotPasswordCommand(string Email) : ICommand<ErrorOr<Success>>;
