using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Features.Test.Attempts;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Queries.GetActiveTest;

/// <summary>
/// Returns the test with the user's latest attempt, starting the first attempt when the assignment is open.
/// Users who already have attempts can always see their latest one, even after the window closes.
/// </summary>
public class GetActiveTestQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetActiveTestQuery, ErrorOr<ActiveTestDto>>
{
    public async Task<ErrorOr<ActiveTestDto>> ExecuteAsync(GetActiveTestQuery query, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var test = await dbContext.LoadForTakerAsync(query.Id, query.UserId, cancellationToken);
        if (test is null)
            return AttemptRules.NotAssigned;

        var isAuthor = test.UserId == query.UserId;
        var assignments = isAuthor
            ? []
            : await dbContext.Set<TestGroup>().ForMember(query.Id, query.UserEmail).ToListAsync(cancellationToken);

        var attempts = test.TestUsers.ToList();
        var latest = attempts.Latest();
        dbContext.ModifiedBy = query.UserId;

        if (latest is null)
        {
            var allowed = AttemptRules.CanStart(isAuthor, assignments, attempts, now);
            if (allowed.IsError)
                return allowed.Errors;

            var paper = await dbContext.ComposePaperAsync(test, cancellationToken);
            Domain.Aggregates.TestAggregate.Test.AddTestUserToTest(test, query.UserId, now, 1, allowed.Value?.ClosesAt, paper);
            var saved = await dbContext.SaveChangesAsync(cancellationToken);
            if (saved.IsError)
                return saved.Errors;
        }
        else if (latest.ExpireIfOverdue(now))
        {
            var saved = await dbContext.SaveChangesAsync(cancellationToken);
            if (saved.IsError)
                return saved.Errors;
        }

        return test.ToTakerDto(query.UserId, isAuthor, assignments, now);
    }
}
