using Decenea.Application.Abstractions.Persistance;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Question.Commands.DeleteQuestions;

public class DeleteQuestionCommandHandler : ICommandHandler<DeleteQuestionsCommand, ErrorOr<bool>>
{
    private readonly IDeceneaDbContext _dbContext;
    public DeleteQuestionCommandHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    /// <summary>
    /// Archives the author's questions: they leave the bank and can't be added to tests, but tests and past
    /// attempts that use them keep working.
    /// </summary>
    public async Task<ErrorOr<bool>> ExecuteAsync(DeleteQuestionsCommand command, CancellationToken ct)
    {
        var questions = await _dbContext
            .Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Where(i => i.UserId == command.UserId && command.QuestionIds.Contains(i.Id))
            .ToListAsync(ct);

        if (questions.Count == 0)
            return Error.NotFound("Question.NotFound", "Question not found.");

        var now = DateTime.UtcNow;
        foreach (var question in questions)
            question.Archive(now);

        _dbContext.ModifiedBy = command.UserId;
        var saved = await _dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : true;
    }
}