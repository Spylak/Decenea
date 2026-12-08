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
    public async Task<ErrorOr<bool>> ExecuteAsync(DeleteQuestionsCommand command, CancellationToken ct)
    {
        var result = await _dbContext
            .Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Where(i => i.UserId == command.UserId && command.QuestionIds.Contains(i.Id))
            .ExecuteDeleteAsync(ct);

        return result == 1;
    }
}