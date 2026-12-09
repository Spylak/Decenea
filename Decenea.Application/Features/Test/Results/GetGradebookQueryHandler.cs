using Decenea.Application.Abstractions.Persistance;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Results;

/// <summary>
/// The author's view of a test: one row per assigned member (or anyone with an attempt) showing their best
/// graded attempt, falling back to the latest. Members who never started appear as NotStarted.
/// </summary>
public class GetGradebookQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetGradebookQuery, ErrorOr<GradebookDto>>
{
    public async Task<ErrorOr<GradebookDto>> ExecuteAsync(GetGradebookQuery query, CancellationToken ct)
    {
        var test = await dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .AsNoTracking()
            .Include(t => t.Pools)
            .Include(t => t.TestQuestions).ThenInclude(tq => tq.Question)
            .Include(t => t.TestUsers).ThenInclude(u => u.TestAnswers)
            .Include(t => t.TestUsers).ThenInclude(u => u.Paper).ThenInclude(p => p.QuestionVersion)
            .Include(t => t.TestUsers).ThenInclude(u => u.User)
            .Include(t => t.TestGroups).ThenInclude(tg => tg.Group!).ThenInclude(g => g.GroupMembers)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == query.TestId && t.UserId == query.UserId, ct);

        if (test is null)
            return Error.NotFound("Gradebook.NotFound", "Test not found.");

        // Columns: the test's current questions, then any other question an attempt was given.
        var questions = test.TestQuestions
            .Where(tq => tq.Question is not null)
            .OrderBy(tq => tq.Order ?? int.MaxValue)
            .Select(tq => (tq.QuestionId, Title: tq.Question!.Title, Weight: tq.Weight ?? TestQuestion.DefaultWeight))
            .ToList();
        foreach (var given in test.TestUsers.SelectMany(u => u.Paper).Where(p => p.QuestionVersion is not null)
                     .OrderBy(p => p.Position))
        {
            if (questions.All(q => q.QuestionId != given.QuestionId))
                questions.Add((given.QuestionId, given.QuestionVersion!.Title, given.Weight));
        }

        var memberEmails = test.TestGroups
            .SelectMany(tg => tg.Group?.GroupMembers ?? [])
            .Where(m => m.GroupRole == GroupRole.Member)
            .Select(m => m.GroupUserEmail);

        var attemptsByEmail = test.TestUsers
            .Where(u => u.User is not null)
            .GroupBy(u => u.User!.Email)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var rows = memberEmails
            .Concat(attemptsByEmail.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(email => Row(email, attemptsByEmail.GetValueOrDefault(email) ?? [], questions))
            .OrderBy(r => r.Email, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new GradebookDto
        {
            TestId = test.Id,
            Title = test.Title,
            MaxScore = test.MaxScore(),
            Questions = questions.Select(tq => new GradebookQuestionDto
            {
                QuestionId = tq.QuestionId,
                Title = tq.Title,
                Weight = tq.Weight,
                AverageScore = Average(rows.Where(r => r.Score is not null).Select(r => r.QuestionScores.GetValueOrDefault(tq.QuestionId)))
            }).ToList(),
            Rows = rows
        };
    }

    private static GradebookRowDto Row(string email, List<TestUser> attempts, List<(string QuestionId, string Title, double Weight)> questions)
    {
        var shown = attempts.Where(a => a.IsGraded).OrderByDescending(a => a.Score).ThenBy(a => a.AttemptNumber).FirstOrDefault()
                    ?? attempts.MaxBy(a => a.AttemptNumber);
        var user = attempts.FirstOrDefault()?.User;

        return new GradebookRowDto
        {
            Email = email,
            UserId = user?.Id,
            Name = user is null ? null : $"{user.FirstName} {user.LastName}".Trim(),
            Status = shown?.Status ?? AttemptStatus.NotStarted,
            AttemptsUsed = attempts.Count,
            AttemptNumber = shown?.AttemptNumber,
            Score = shown is { IsGraded: true } ? shown.Score : null,
            Percentage = shown is { IsGraded: true } ? GetResultsQueryHandler.Percentage(shown.Score, shown.MaxScore) : null,
            PendingReviews = shown?.PendingReviews ?? 0,
            FinishedAt = shown?.FinishedAt,
            QuestionScores = shown is { IsGraded: true }
                ? questions.ToDictionary(tq => tq.QuestionId,
                    tq => (double?)(shown.TestAnswers.FirstOrDefault(a => a.QuestionId == tq.QuestionId)?.Score ?? 0))
                : []
        };
    }

    private static double? Average(IEnumerable<double?> scores)
    {
        var values = scores.Where(s => s is not null).Select(s => s!.Value).ToList();
        return values.Count == 0 ? null : Math.Round(values.Average(), 2);
    }
}
