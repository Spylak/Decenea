using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Options;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.Account.ResetPassword;

/// <summary>Sets a new password from an emailed link and signs the user out everywhere.</summary>
public class ResetPasswordCommandHandler(IDeceneaDbContext dbContext, IOptions<AuthOptions> authOptions)
    : ICommandHandler<ResetPasswordCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> ExecuteAsync(ResetPasswordCommand command, CancellationToken ct)
    {
        var passwordHelper = new PasswordHelper(authOptions.Value.PepperBytes);
        var strength = passwordHelper.ValidatePassword(command.NewPassword);
        if (strength.IsError)
            return strength.Errors;

        var token = await dbContext.FindValidAsync(command.UserId, command.Token, AccountTokenPurpose.PasswordReset, ct);
        if (token is null)
            return AccountTokens.Invalid;

        var now = DateTime.UtcNow;
        token.MarkUsed(now);
        token.User!.SetPassword(passwordHelper.HashPassword(command.NewPassword));
        // Reaching the link proves control of the inbox, so the address counts as verified too.
        token.User.EmailConfirmed = true;
        await dbContext.RevokeSessionsAsync(token.UserId, now, ct);

        dbContext.ModifiedBy = token.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : Result.Success;
    }
}
