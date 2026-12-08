using Decenea.Common.DataTransferObjects.Auth;
using FastEndpoints;

namespace Decenea.Application.Features.User.Commands.LoginUser;

public record LoginUserCommand(string Email,
    string Password,
    bool RememberMe,
    string? Device = null) : ICommand<ErrorOr<LoginUserResponse>>;