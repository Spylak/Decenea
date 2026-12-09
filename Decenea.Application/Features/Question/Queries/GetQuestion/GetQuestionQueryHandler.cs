using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Question;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Question.Queries.GetQuestion;

public class GetQuestionQueryHandler : ICommandHandler<GetQuestionQuery, ErrorOr<QuestionDto>>
{
    private readonly IDeceneaDbContext _dbContext;
    public GetQuestionQueryHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<ErrorOr<QuestionDto>> ExecuteAsync(GetQuestionQuery query, CancellationToken ct)
    {
        var questionDto = await _dbContext
            .Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Include(i => i.Versions.OrderByDescending(v => v.Number).Take(1))
            .FirstOrDefaultAsync(i => i.UserId == query.UserId && i.Id == query.QuestionId, ct);

        if (questionDto == null)
        {
            return Error.NotFound(description: "Question not found");
        }

        return questionDto.QuestionToQuestionDto();
    }
}