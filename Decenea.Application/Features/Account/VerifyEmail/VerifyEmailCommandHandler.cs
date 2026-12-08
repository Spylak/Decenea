using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Options;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.Account.VerifyEmail;

/// <summary>Confirms the email address from the emailed link; verified guests become members.</summary>
public class VerifyEmailCommandHandler(IDeceneaDbContext dbContext, IOptions<AccountOptions> options)
    : ICommandHandler<VerifyEmailCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> ExecuteAsync(VerifyEmailCommand command, CancellationToken ct)
    {
        var token = await dbContext.FindValidAsync(command.UserId, command.Token, AccountTokenPurpose.EmailVerification, ct);
        if (token is null)
            return AccountTokens.Invalid;

        var now = DateTime.UtcNow;
        token.MarkUsed(now);
        token.User!.ConfirmEmail(now, options.Value.IsBootstrapSuperAdmin(token.User.Email));

        dbContext.ModifiedBy = token.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : Result.Success;
    }
}
