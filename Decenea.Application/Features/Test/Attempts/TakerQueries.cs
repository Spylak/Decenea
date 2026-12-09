using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Attempts;

public static class TakerQueries
{
    /// <summary>The test's questions plus all of this user's attempts and answers.</summary>
    public static Task<Domain.Aggregates.TestAggregate.Test?> LoadForTakerAsync(this IDeceneaDbContext dbContext,
        string testId, string userId, CancellationToken cancellationToken) =>
        dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .Include(t => t.Pools)
            .Include(t => t.TestQuestions)
            .ThenInclude(tq => tq.Question)
            .ThenInclude(q => q!.Versions.OrderByDescending(v => v.Number).Take(1))
            .Include(t => t.TestUsers.Where(u => u.UserId == userId))
            .ThenInclude(u => u.TestAnswers)
            .Include(t => t.TestUsers.Where(u => u.UserId == userId))
            .ThenInclude(u => u.Paper)
            .ThenInclude(p => p.QuestionVersion)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == testId, cancellationToken);

    public static ActiveTestDto ToTakerDto(this Domain.Aggregates.TestAggregate.Test test, string userId, bool isAuthor,
        IReadOnlyCollection<TestGroup> assignments, DateTime nowUtc)
    {
        var dto = test.TestToActiveTestDto(userId, nowUtc);
        var attempts = test.TestUsers.Where(u => u.UserId == userId).ToList();
        var assignment = isAuthor ? null : AttemptRules.Effective(assignments, nowUtc);

        dto.MaxAttempts = assignment?.MaxAttempts;
        dto.OpensAt = assignment?.OpensAt;
        dto.ClosesAt = assignment?.ClosesAt;
        dto.CanStartNewAttempt = !AttemptRules.CanStart(isAuthor, assignments, attempts, nowUtc).IsError;
        return dto;
    }
}
