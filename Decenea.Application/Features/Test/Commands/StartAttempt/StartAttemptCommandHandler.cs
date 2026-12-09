using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Features.Test.Attempts;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Commands.StartAttempt;

/// <summary>Starts the next attempt once the previous one has finished, if the assignment allows another.</summary>
public class StartAttemptCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<StartAttemptCommand, ErrorOr<ActiveTestDto>>
{
    public async Task<ErrorOr<ActiveTestDto>> ExecuteAsync(StartAttemptCommand command, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var test = await dbContext.LoadForTakerAsync(command.TestId, command.UserId, ct);
        if (test is null)
            return AttemptRules.NotAssigned;

        var isAuthor = test.UserId == command.UserId;
        var assignments = isAuthor
            ? []
            : await dbContext.Set<TestGroup>().ForMember(command.TestId, command.UserEmail).ToListAsync(ct);

        var attempts = test.TestUsers.ToList();
        attempts.Latest()?.ExpireIfOverdue(now);

        var allowed = AttemptRules.CanStart(isAuthor, assignments, attempts, now);
        if (allowed.IsError)
            return allowed.Errors;

        var attemptNumber = (attempts.Latest()?.AttemptNumber ?? 0) + 1;
        var paper = await dbContext.ComposePaperAsync(test, ct);
        Domain.Aggregates.TestAggregate.Test.AddTestUserToTest(test, command.UserId, now, attemptNumber, allowed.Value?.ClosesAt, paper);

        dbContext.ModifiedBy = command.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        if (saved.IsError)
            return saved.Errors;

        return test.ToTakerDto(command.UserId, isAuthor, assignments, now);
    }
}
