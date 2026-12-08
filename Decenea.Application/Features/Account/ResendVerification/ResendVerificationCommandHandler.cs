using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Options;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.Account.ResendVerification;

/// <summary>Sends a new verification link. Always succeeds, so it reveals nothing about which emails exist.</summary>
public class ResendVerificationCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<ResendVerificationCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> ExecuteAsync(ResendVerificationCommand command, CancellationToken ct)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().FirstOrDefaultAsync(u => u.Email == command.Email, ct);
        if (user is null || user.EmailConfirmed)
            return Result.Success;

        user.RequestEmailVerification();
        dbContext.ModifiedBy = user.Id;
        await dbContext.SaveChangesAsync(ct);
        return Result.Success;
    }
}
