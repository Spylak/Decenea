using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Options;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.Account.ForgotPassword;

/// <summary>Emails a reset link if the account exists. Always succeeds, so it reveals nothing.</summary>
public class ForgotPasswordCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<ForgotPasswordCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> ExecuteAsync(ForgotPasswordCommand command, CancellationToken ct)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Email == command.Email, ct);
        if (user is null)
            return Result.Success;

        user.RequestPasswordReset();
        dbContext.ModifiedBy = user.Id;
        await dbContext.SaveChangesAsync(ct);
        return Result.Success;
    }
}
