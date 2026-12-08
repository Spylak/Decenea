using Decenea.Common.DataTransferObjects.User;
using Decenea.Common.Enums;
using FastEndpoints;

namespace Decenea.Application.Features.Account.ChangeUserRole;

public record ChangeUserRoleCommand(string ActorUserId, string UserId, UserRole Role) : ICommand<ErrorOr<UserDto>>;
