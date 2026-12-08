using FastEndpoints;

namespace Decenea.Application.Features.Account.VerifyEmail;

public record VerifyEmailCommand(string UserId, string Token) : ICommand<ErrorOr<Success>>;
