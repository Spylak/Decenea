using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Queries.GetActiveTest;

public class GetActiveTestQueryHandler : ICommandHandler<GetActiveTestQuery, ErrorOr<ActiveTestDto>>
{
    private readonly IDeceneaDbContext _dbContext;
    public GetActiveTestQueryHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<ErrorOr<ActiveTestDto>> ExecuteAsync(GetActiveTestQuery query, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var canAccess = await _dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .AnyAsync(t => t.Id == query.Id &&
                           (t.UserId == query.UserId
                            || t.TestUsers.Any(u => u.UserId == query.UserId)
                            || t.TestGroups.Any(g => g.EndTime >= now &&
                                                     g.Group!.GroupMembers.Any(m => m.GroupUserEmail == query.UserEmail))),
                cancellationToken);

        if (!canAccess)
            return Error.NotFound(description: "Test not found.");

        // Load the questions and only this user's attempt.
        var test = await _dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .Include(t => t.TestQuestions)
            .ThenInclude(tq => tq.Question)
            .Include(t => t.TestUsers.Where(u => u.UserId == query.UserId))
            .ThenInclude(u => u.TestAnswers)
            .AsSplitQuery()
            .FirstAsync(t => t.Id == query.Id, cancellationToken);

        if (test.TestUsers.All(u => u.UserId != query.UserId))
        {
            _dbContext.ModifiedBy = query.UserId;
            Domain.Aggregates.TestAggregate.Test.AddTestUserToTest(test, query.UserId, now);
            var saveResult = await _dbContext.SaveChangesAsync(cancellationToken);
            if (saveResult.IsError)
                return saveResult.Errors;
        }

        return test.TestToActiveTestDto(query.UserId, now);
    }
}