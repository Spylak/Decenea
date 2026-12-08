using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Features.Test.Attempts;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Queries.GetAssignedTests;

/// <summary>Every test assigned to the user through their groups, with its window and the user's attempts.</summary>
public class GetAssignedTestsQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetAssignedTestsQuery, ErrorOr<List<AssignedTestDto>>>
{
    public async Task<ErrorOr<List<AssignedTestDto>>> ExecuteAsync(GetAssignedTestsQuery query, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var assignments = await dbContext.Set<TestGroup>()
            .AsNoTracking()
            .Include(tg => tg.Test)
            .Where(tg => tg.Group!.GroupMembers.Any(m => m.GroupUserEmail == query.UserEmail))
            .ToListAsync(ct);

        var testIds = assignments.Select(a => a.TestId).Distinct().ToList();
        var attempts = await dbContext.Set<TestUser>()
            .AsNoTracking()
            .Where(u => u.UserId == query.UserId && testIds.Contains(u.TestId))
            .ToListAsync(ct);

        return assignments
            .Where(a => a.Test is not null)
            .GroupBy(a => a.TestId)
            .Select(group =>
            {
                var effective = AttemptRules.Effective(group, now)!;
                var mine = attempts.Where(u => u.TestId == group.Key).ToList();
                var latest = mine.Latest();
                return new AssignedTestDto
                {
                    TestId = group.Key,
                    Title = effective.Test!.Title,
                    Description = effective.Test.Description,
                    MinutesToComplete = effective.Test.MinutesToComplete,
                    Availability = effective.AvailabilityAt(now),
                    OpensAt = effective.OpensAt,
                    ClosesAt = effective.ClosesAt,
                    MaxAttempts = effective.MaxAttempts,
                    AttemptsUsed = mine.Count,
                    LatestAttemptStatus = latest?.Status ?? AttemptStatus.NotStarted,
                    CanContinue = latest is not null && latest.AcceptsAnswersAt(now),
                    CanStart = !AttemptRules.CanStart(false, group.ToList(), mine, now).IsError
                };
            })
            .OrderBy(t => t.Availability)
            .ThenBy(t => t.ClosesAt ?? DateTime.MaxValue)
            .ToList();
    }
}
