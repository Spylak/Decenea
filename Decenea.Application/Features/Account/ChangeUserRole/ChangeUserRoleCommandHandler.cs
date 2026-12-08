using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.User;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Account.ChangeUserRole;

/// <summary>
/// Admins manage members and guests; only super admins can grant or change admin and super admin roles.
/// Nobody changes their own role. The new role applies from the user's next token refresh or login.
/// </summary>
public class ChangeUserRoleCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<ChangeUserRoleCommand, ErrorOr<UserDto>>
{
    public async Task<ErrorOr<UserDto>> ExecuteAsync(ChangeUserRoleCommand command, CancellationToken ct)
    {
        if (!Enum.IsDefined(command.Role))
            return Error.Validation("Roles.Unknown", "Unknown role.");
        if (command.ActorUserId == command.UserId)
            return Error.Forbidden("Roles.Self", "You can't change your own role.");

        var users = await dbContext.Set<Domain.Aggregates.UserAggregate.User>()
            .Where(u => u.Id == command.ActorUserId || u.Id == command.UserId)
            .ToListAsync(ct);
        var actor = users.FirstOrDefault(u => u.Id == command.ActorUserId);
        var target = users.FirstOrDefault(u => u.Id == command.UserId);
        if (actor is null || target is null)
            return Error.NotFound(description: "User not found.");

        var allowed = actor.Role switch
        {
            UserRole.SuperAdmin => true,
            UserRole.Admin => target.Role is UserRole.Member or UserRole.Guest && command.Role is UserRole.Member or UserRole.Guest,
            _ => false
        };
        if (!allowed)
            return Error.Forbidden("Roles.NotAllowed", "You can't assign that role to this user.");

        target.Role = command.Role;
        dbContext.ModifiedBy = actor.Id;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : target.UserToUserDto();
    }
}
