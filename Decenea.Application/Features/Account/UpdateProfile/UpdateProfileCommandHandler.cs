using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.User;
using Decenea.Common.Extensions;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Account.UpdateProfile;

/// <summary>Updates the caller's own profile. The email address is not editable here.</summary>
public class UpdateProfileCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<UpdateProfileCommand, ErrorOr<UserDto>>
{
    public async Task<ErrorOr<UserDto>> ExecuteAsync(UpdateProfileCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.FirstName) || string.IsNullOrWhiteSpace(command.LastName))
            return Error.Validation("Profile.Name", "First and last name are required.");

        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Id == command.UserId, ct);
        if (user is null)
            return Error.NotFound(description: "User not found.");

        if (command.Version is not null && command.Version != user.Version)
            return ErrorOrExt.ConcurrencyError(user.UserToUserDto());

        user.UpdateProfile(command.FirstName.Trim(), command.MiddleName.Trim(), command.LastName.Trim(),
            command.UserName?.Trim(), command.PhoneNumber?.Trim());

        dbContext.ModifiedBy = user.Id;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : user.UserToUserDto();
    }
}
