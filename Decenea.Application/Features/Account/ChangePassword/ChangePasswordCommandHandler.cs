using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Options;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.Account.ChangePassword;

/// <summary>Changes the password after checking the current one, and ends the user's other sessions.</summary>
public class ChangePasswordCommandHandler(IDeceneaDbContext dbContext, IOptions<AuthOptions> authOptions)
    : ICommandHandler<ChangePasswordCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> ExecuteAsync(ChangePasswordCommand command, CancellationToken ct)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Id == command.UserId, ct);
        if (user is null)
            return Error.NotFound(description: "User not found.");

        var passwordHelper = new PasswordHelper(authOptions.Value.PepperBytes);
        if (!passwordHelper.VerifyPassword(command.CurrentPassword, user.PasswordHash))
            return Error.Validation("Account.WrongPassword", "The current password is incorrect.");

        var strength = passwordHelper.ValidatePassword(command.NewPassword);
        if (strength.IsError)
            return strength.Errors;

        user.SetPassword(passwordHelper.HashPassword(command.NewPassword));
        await dbContext.RevokeSessionsAsync(user.Id, DateTime.UtcNow, ct);

        dbContext.ModifiedBy = user.Id;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : Result.Success;
    }
}
