using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.TestAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Attempts;

public static class PaperBuilding
{
    /// <summary>The author's current bank questions for each of the test's pool tags, with their current version.</summary>
    public static async Task<Dictionary<string, IReadOnlyList<Domain.Aggregates.QuestionAggregate.Question>>> LoadPoolCandidatesAsync(
        this IDeceneaDbContext dbContext, Domain.Aggregates.TestAggregate.Test test, CancellationToken ct)
    {
        var tags = test.Pools.Select(p => p.Tag).ToList();
        if (tags.Count == 0)
            return [];

        var candidates = await dbContext.Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Include(q => q.Versions.OrderByDescending(v => v.Number).Take(1))
            .Where(q => q.UserId == test.UserId && q.ArchivedAt == null && q.Tags.Any(t => tags.Contains(t)))
            .AsSplitQuery()
            .ToListAsync(ct);

        return tags.ToDictionary(tag => tag,
            tag => (IReadOnlyList<Domain.Aggregates.QuestionAggregate.Question>)candidates.Where(q => q.Tags.Contains(tag)).ToList());
    }

    /// <summary>Composes a new attempt's paper. The test must be loaded with its questions' current versions and its pools.</summary>
    public static async Task<List<(QuestionVersion Version, double Weight, string Content)>> ComposePaperAsync(
        this IDeceneaDbContext dbContext, Domain.Aggregates.TestAggregate.Test test, CancellationToken ct, Random? random = null) =>
        PaperComposer.Compose(test, await dbContext.LoadPoolCandidatesAsync(test, ct), random ?? Random.Shared);
}
