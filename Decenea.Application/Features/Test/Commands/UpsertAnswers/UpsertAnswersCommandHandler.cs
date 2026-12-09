using Decenea.Application.Features.Test.Attempts;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Extensions;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Commands.UpsertAnswers;

public class UpsertAnswersCommandHandler : ICommandHandler<UpsertAnswersCommand, ErrorOr<List<TestAnswerDto>>>
{
    private readonly IDeceneaDbContext _dbContext;

    public UpsertAnswersCommandHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ErrorOr<List<TestAnswerDto>>> ExecuteAsync(UpsertAnswersCommand command, CancellationToken ct)
    {
        _dbContext.ModifiedBy = command.UserId;
        var now = DateTime.UtcNow;
        // Answers always go to the latest attempt.
        var testUser = await _dbContext.Set<TestUser>()
            .Include(i => i.TestAnswers)
            .Include(i => i.Paper)
            .ThenInclude(p => p.QuestionVersion)
            .AsSplitQuery()
            .Where(i => i.UserId == command.UserId && i.TestId == command.TestId)
            .OrderByDescending(i => i.AttemptNumber)
            .FirstOrDefaultAsync(ct);

        if (testUser == null)
        {
            // Answering before opening the test starts the first attempt, under the same rules as opening it.
            var test = await _dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
                .Include(t => t.Pools)
                .Include(t => t.TestQuestions)
                .ThenInclude(tq => tq.Question)
                .ThenInclude(q => q!.Versions.OrderByDescending(v => v.Number).Take(1))
                .FirstOrDefaultAsync(t => t.Id == command.TestId, ct);
            if (test is null)
                return AttemptRules.NotAssigned;

            var assignments = await _dbContext.Set<TestGroup>().ForMember(command.TestId, command.UserEmail).ToListAsync(ct);
            var allowed = AttemptRules.CanStart(test.UserId == command.UserId, assignments, [], now);
            if (allowed.IsError)
                return allowed.Errors;

            var paper = await _dbContext.ComposePaperAsync(test, ct);
            testUser = Domain.Aggregates.TestAggregate.Test.AddTestUserToTest(test, command.UserId, now, 1, allowed.Value?.ClosesAt, paper);
        }

        if (testUser.ExpireIfOverdue(now))
        {
            await _dbContext.SaveChangesAsync(ct);
            return TestUser.TimeUp;
        }

        if (!testUser.IsOpen)
            return TestUser.AttemptClosed;

        // Only questions on this attempt's paper can be answered, in the shape of the version given.
        var questionTypes = testUser.Paper
            .Where(p => p.QuestionVersion is not null)
            .ToDictionary(p => p.QuestionId, p => p.QuestionVersion!.QuestionType);

        var testQuestionIds = questionTypes.Keys.ToHashSet();

        // A submission must have the shape of its question's type.
        var contentErrors = command.Answers
            .Where(a => questionTypes.ContainsKey(a.QuestionId))
            .Select(a => (Answer: a, Parsed: QuestionContent.Parse(questionTypes[a.QuestionId], a.SerializedQuestionContent)))
            .Where(x => x.Parsed.IsError)
            .Select(x => Error.Validation($"Answers[{x.Answer.QuestionId}].Content", x.Parsed.FirstError.Description))
            .ToList();
        if (contentErrors.Count > 0)
            return contentErrors;

        // One answer per question: the last one in the request wins.
        var requestedAnswers = command
            .Answers
            .Where(i => testQuestionIds.Contains(i.QuestionId))
            .GroupBy(i => i.QuestionId)
            .Select(g => g.Last())
            .ToList();

        var savedAnswers = new List<TestAnswer>();
        foreach (var requested in requestedAnswers)
        {
            var existing = testUser.TestAnswers.FirstOrDefault(i => i.QuestionId == requested.QuestionId);
            if (existing is null)
            {
                existing = new TestAnswer
                {
                    QuestionId = requested.QuestionId,
                    TestUserId = testUser.Id,
                    SerializedQuestionContent = requested.SerializedQuestionContent,
                };
                testUser.TestAnswers.Add(existing);
            }
            else
            {
                if (requested.Version is not null && requested.Version != existing.Version)
                    return ErrorOrExt.ConcurrencyError(new TestAnswerDto
                    {
                        Id = existing.Id,
                        QuestionId = existing.QuestionId,
                        SerializedQuestionContent = existing.SerializedQuestionContent,
                        Version = existing.Version
                    });

                existing.SerializedQuestionContent = requested.SerializedQuestionContent;
            }

            savedAnswers.Add(existing);
        }


        var saveResult = await _dbContext.SaveChangesAsync(ct);
        if (saveResult.IsError)
            return saveResult.Errors;

        var result = savedAnswers
            .Select(i => new TestAnswerDto
            {
                Id = i.Id,
                QuestionId = i.QuestionId,
                SerializedQuestionContent = i.SerializedQuestionContent,
                Version = i.Version
            }).ToList();

        return result;
    }
}