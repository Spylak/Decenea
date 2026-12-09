using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Features.Test.Attempts;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Aggregates.TestAggregate.Grading;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Authoring;

public record DuplicateTestCommand(string UserId, string TestId) : ICommand<ErrorOr<TestDto>>;

public class DuplicateTestCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<DuplicateTestCommand, ErrorOr<TestDto>>
{
    public async Task<ErrorOr<TestDto>> ExecuteAsync(DuplicateTestCommand command, CancellationToken ct)
    {
        var test = await dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .Include(t => t.TestQuestions)
            .Include(t => t.Pools)
            .FirstOrDefaultAsync(t => t.Id == command.TestId && t.UserId == command.UserId, ct);
        if (test is null)
            return Error.NotFound("Test.NotFound", "Test not found.");

        var copy = test.Duplicate();
        await dbContext.Set<Domain.Aggregates.TestAggregate.Test>().AddAsync(copy, ct);
        dbContext.ModifiedBy = command.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : copy.TestToTestDto();
    }
}

internal static class PreviewLoading
{
    /// <summary>The author's test with each question's current version (the one a new attempt would get).</summary>
    public static Task<Domain.Aggregates.TestAggregate.Test?> LoadForPreviewAsync(this IDeceneaDbContext dbContext,
        string testId, string userId, CancellationToken ct) =>
        dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .AsNoTracking()
            .Include(t => t.Pools)
            .Include(t => t.TestQuestions)
            .ThenInclude(tq => tq.Question)
            .ThenInclude(q => q!.Versions.OrderByDescending(v => v.Number).Take(1))
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == testId && t.UserId == userId, ct);
}

public record PreviewTestQuery(string UserId, string TestId) : ICommand<ErrorOr<ActiveTestDto>>;

/// <summary>The test exactly as a new taker would get it. Nothing is recorded.</summary>
public class PreviewTestQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<PreviewTestQuery, ErrorOr<ActiveTestDto>>
{
    public async Task<ErrorOr<ActiveTestDto>> ExecuteAsync(PreviewTestQuery query, CancellationToken ct)
    {
        var test = await dbContext.LoadForPreviewAsync(query.TestId, query.UserId, ct);
        if (test is null)
            return Error.NotFound("Test.NotFound", "Test not found.");

        // A throwaway attempt, never saved, gets a paper composed like a real attempt's.
        var preview = TestUser.Start(query.UserId, test.Id, DateTime.UtcNow, test.MinutesToComplete);
        preview.SetPaper(await dbContext.ComposePaperAsync(test, ct));

        return new ActiveTestDto
        {
            Id = test.Id,
            Title = test.Title,
            Description = test.Description,
            MinutesToComplete = test.MinutesToComplete,
            Questions = preview.Paper.Select(p => p.ToQuestionDto()).ToList()
        };
    }
}

public record CheckPreviewAnswersCommand(string UserId, string TestId, List<TestAnswerDto> Answers) : ICommand<ErrorOr<PreviewCheckDto>>;

/// <summary>Grades answers against the current versions without storing anything.</summary>
public class CheckPreviewAnswersCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<CheckPreviewAnswersCommand, ErrorOr<PreviewCheckDto>>
{
    public async Task<ErrorOr<PreviewCheckDto>> ExecuteAsync(CheckPreviewAnswersCommand command, CancellationToken ct)
    {
        var test = await dbContext.LoadForPreviewAsync(command.TestId, command.UserId, ct);
        if (test is null)
            return Error.NotFound("Test.NotFound", "Test not found.");

        // Gradable: the test's own questions and anything its pools could have drawn.
        var gradable = test.PaperFor().Select(p => (p.Version, p.Weight)).ToList();
        foreach (var (tag, candidates) in await dbContext.LoadPoolCandidatesAsync(test, ct))
        {
            var weight = test.Pools.First(p => p.Tag == tag).EffectiveWeight;
            gradable.AddRange(candidates
                .Where(q => q.CurrentVersion is not null && gradable.All(g => g.Version.QuestionId != q.Id))
                .Select(q => (q.CurrentVersion!, weight)));
        }

        var result = new PreviewCheckDto { MaxScore = test.MaxScore() };
        foreach (var answer in command.Answers)
        {
            var match = gradable.FirstOrDefault(g => g.Version.QuestionId == answer.QuestionId);
            if (match.Version is null)
                continue;

            var score = Math.Round(AnswerGrader.Grade(match.Version.QuestionType, match.Version.SerializedAnsweredContent, answer.SerializedQuestionContent) * match.Weight, 4);
            result.Questions.Add(new PreviewQuestionScoreDto { QuestionId = answer.QuestionId, Score = score, Weight = match.Weight });
        }

        result.Score = result.Questions.Sum(q => q.Score);
        return result;
    }
}
