using Decenea.Common.DataTransferObjects.User;
using FastEndpoints;

namespace Decenea.Application.Features.Account.GetProfile;

public record GetProfileQuery(string UserId) : ICommand<ErrorOr<UserDto>>;
