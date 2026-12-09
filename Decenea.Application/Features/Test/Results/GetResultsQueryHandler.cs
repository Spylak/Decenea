using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Features.Test.Attempts;
using Decenea.Application.Features.Test.Grading;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Results;

/// <summary>
/// The taker's own result. Nothing is revealed until the attempt is graded and the test's release time
/// has passed; correct answers only when the test is set to show them.
/// </summary>
public class GetResultsQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetResultsQuery, ErrorOr<AttemptResultDto>>
{
    public async Task<ErrorOr<AttemptResultDto>> ExecuteAsync(GetResultsQuery query, CancellationToken ct)
    {
        var attempts = await dbContext.Set<TestUser>()
            .AsNoTracking()
            .WithGradingData()
            .Where(u => u.TestId == query.TestId && u.UserId == query.UserId)
            .ToListAsync(ct);

        var attempt = query.Attempt is { } number ? attempts.FirstOrDefault(a => a.AttemptNumber == number) : attempts.Latest();
        if (attempt?.Test is null)
            return Error.NotFound("Results.NotFound", "You have no attempt at this test.");

        var test = attempt.Test;
        var released = attempt.IsGraded && test.ResultsReleasedAt(DateTime.UtcNow);
        var result = new AttemptResultDto
        {
            TestId = test.Id,
            Title = test.Title,
            AttemptNumber = attempt.AttemptNumber,
            Status = attempt.Status,
            FinishedAt = attempt.FinishedAt,
            Released = released,
            PendingReviews = attempt.PendingReviews,
            ReleaseAt = test.ResultsReleaseAt,
            Visibility = test.ResultsVisibility
        };

        if (!released)
            return result;

        var showAnswers = test.ResultsVisibility == ResultsVisibility.WithCorrectAnswers;
        result.Score = attempt.Score;
        result.MaxScore = attempt.MaxScore;
        result.Percentage = Percentage(attempt.Score, attempt.MaxScore);
        // The questions as this attempt was given them, even if they were edited since.
        result.Questions = attempt.Paper
            .Where(p => p.QuestionVersion is not null)
            .OrderBy(p => p.Position)
            .Select(p =>
            {
                var answer = attempt.TestAnswers.FirstOrDefault(a => a.QuestionId == p.QuestionId);
                return new QuestionResultDto
                {
                    QuestionId = p.QuestionId,
                    Title = p.QuestionVersion!.Title,
                    Description = p.QuestionVersion.Description,
                    QuestionType = p.QuestionVersion.QuestionType,
                    Weight = p.Weight,
                    Score = answer?.Score ?? 0,
                    YourAnswer = answer?.SerializedQuestionContent,
                    CorrectAnswer = showAnswers ? p.QuestionVersion.SerializedAnsweredContent : null,
                    ReviewerComment = answer?.ReviewerComment
                };
            })
            .ToList();

        return result;
    }

    public static double? Percentage(double? score, double? max) =>
        score is { } s && max is > 0 ? Math.Round(s / max.Value * 100, 1) : null;
}
