using FastEndpoints;

namespace Decenea.Application.Features.Account.ResendVerification;

public record ResendVerificationCommand(string Email) : ICommand<ErrorOr<Success>>;
