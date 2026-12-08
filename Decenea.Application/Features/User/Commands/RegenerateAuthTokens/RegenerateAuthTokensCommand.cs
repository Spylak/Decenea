using Decenea.Common.DataTransferObjects.Auth;
using FastEndpoints;

namespace Decenea.Application.Features.User.Commands.RegenerateAuthTokens;

public record RegenerateAuthTokensCommand(string RefreshToken, string? Device = null) : ICommand<ErrorOr<AuthTokensResponse>>;
