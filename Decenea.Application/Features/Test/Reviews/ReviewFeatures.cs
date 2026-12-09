using Decenea.Application.Abstractions.Persistance;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Reviews;

internal static class ReviewMapping
{
    public static IQueryable<TestUser> WithReviewData(this IQueryable<TestUser> attempts) => attempts
        .Include(u => u.Test)
        .Include(u => u.User)
        .Include(u => u.TestAnswers)
        .Include(u => u.Paper).ThenInclude(p => p.QuestionVersion)
        .AsSplitQuery();

    public static ReviewItemDto ToReviewItem(this TestUser attempt, TestAnswer answer)
    {
        var paper = attempt.Paper.First(p => p.QuestionId == answer.QuestionId);
        var version = paper.QuestionVersion!;
        var (text, rubric) = version.QuestionType == QuestionType.ShortAnswer
            ? (QuestionContent.Parse<ShortAnswer>(answer.SerializedQuestionContent).Value?.Answer,
                QuestionContent.Parse<ShortAnswer>(version.SerializedAnsweredContent).Value?.Rubric)
            : (QuestionContent.Parse<LongAnswer>(answer.SerializedQuestionContent).Value?.Answer,
                QuestionContent.Parse<LongAnswer>(version.SerializedAnsweredContent).Value?.Rubric);

        return new ReviewItemDto
        {
            AnswerId = answer.Id,
            AttemptId = attempt.Id,
            TestId = attempt.TestId,
            TestTitle = attempt.Test?.Title ?? string.Empty,
            QuestionTitle = version.Title,
            QuestionDescription = version.Description,
            QuestionType = version.QuestionType,
            Weight = paper.Weight,
            Answer = text ?? string.Empty,
            Rubric = rubric,
            TakerEmail = attempt.User?.Email,
            TakerName = attempt.User is { } u ? $"{u.FirstName} {u.LastName}".Trim() : null,
            FinishedAt = attempt.FinishedAt,
            Score = answer.Score,
            Comment = answer.ReviewerComment
        };
    }
}

public record GetReviewQueueQuery(string UserId, string? TestId) : ICommand<ErrorOr<List<ReviewItemDto>>>;

/// <summary>Written answers on the author's tests that still need a score, oldest first.</summary>
public class GetReviewQueueQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetReviewQueueQuery, ErrorOr<List<ReviewItemDto>>>
{
    public async Task<ErrorOr<List<ReviewItemDto>>> ExecuteAsync(GetReviewQueueQuery query, CancellationToken ct)
    {
        var attempts = await dbContext.Set<TestUser>()
            .AsNoTracking()
            .WithReviewData()
            .Where(u => u.Test!.UserId == query.UserId && (query.TestId == null || u.TestId == query.TestId) &&
                        u.TestAnswers.Any(a => a.NeedsReview))
            .ToListAsync(ct);

        return attempts
            .SelectMany(a => a.TestAnswers.Where(x => x.NeedsReview).Select(x => a.ToReviewItem(x)))
            .OrderBy(i => i.FinishedAt)
            .ToList();
    }
}

public record ReviewAnswerCommand(string UserId, string AnswerId, double Score, string? Comment) : ICommand<ErrorOr<ReviewItemDto>>;

/// <summary>The test's author scores a written answer.</summary>
public class ReviewAnswerCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<ReviewAnswerCommand, ErrorOr<ReviewItemDto>>
{
    public async Task<ErrorOr<ReviewItemDto>> ExecuteAsync(ReviewAnswerCommand command, CancellationToken ct)
    {
        var attempt = await dbContext.Set<TestUser>()
            .WithReviewData()
            .FirstOrDefaultAsync(u => u.Test!.UserId == command.UserId && u.TestAnswers.Any(a => a.Id == command.AnswerId), ct);
        if (attempt is null)
            return Error.NotFound("Review.NotFound", "Answer not found.");

        var reviewed = attempt.Review(command.AnswerId, command.Score, command.Comment, command.UserId, DateTime.UtcNow);
        if (reviewed.IsError)
            return reviewed.Errors;

        dbContext.ModifiedBy = command.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : attempt.ToReviewItem(attempt.TestAnswers.First(a => a.Id == command.AnswerId));
    }
}
