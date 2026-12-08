using Decenea.Application.Abstractions.Persistance;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Commands.AddTestQuestions;

public class AddTestQuestionsCommandHandler : ICommandHandler<AddTestQuestionsCommand, ErrorOr<bool>>
{
    private readonly IDeceneaDbContext _dbContext;

    public AddTestQuestionsCommandHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ErrorOr<bool>> ExecuteAsync(AddTestQuestionsCommand command, CancellationToken cancellationToken)
    {
        if (command.QuestionIds.Count == 0)
            return Error.Failure(description: "No questions to add.");

        var test = await _dbContext
            .Set<Domain.Aggregates.TestAggregate.Test>()
            .Include(t => t.TestQuestions)
            .FirstOrDefaultAsync(i => i.Id == command.TestId &&
                                      i.UserId == command.UserId, cancellationToken);

        if (test is null)
            return Error.NotFound(description: "Test not found.");

        // Only the author's own, current questions can be reused.
        var requested = command.QuestionIds.Distinct().ToList();
        var usable = await _dbContext.Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Where(q => requested.Contains(q.Id) && q.UserId == command.UserId && q.ArchivedAt == null)
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);
        if (usable.Count != requested.Count)
            return Error.NotFound("Question.NotFound", "Some questions don't exist in your question bank.");

        _dbContext.ModifiedBy = command.UserId;

        foreach (var questionId in requested.Where(id => test.TestQuestions.All(tq => tq.QuestionId != id)))
        {
            test.AddQuestion(questionId);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}