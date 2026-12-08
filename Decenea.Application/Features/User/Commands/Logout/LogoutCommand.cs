using FastEndpoints;

namespace Decenea.Application.Features.User.Commands.Logout;

public record LogoutCommand(string RefreshToken) : ICommand<ErrorOr<Success>>;
