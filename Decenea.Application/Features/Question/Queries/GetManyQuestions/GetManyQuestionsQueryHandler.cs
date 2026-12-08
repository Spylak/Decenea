using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Question;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Question.Queries.GetManyQuestions;

public class GetManyQuestionsQueryHandler : ICommandHandler<GetManyQuestionsQuery, ErrorOr<IEnumerable<QuestionDto>>>
{
    private readonly IDeceneaDbContext _dbContext;
    public GetManyQuestionsQueryHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<ErrorOr<IEnumerable<QuestionDto>>> ExecuteAsync(GetManyQuestionsQuery query, CancellationToken ct)
    {
        var questionDtos = await _dbContext
            .Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Where(i => i.UserId == query.UserId && i.ArchivedAt == null)
            .Include(i => i.Versions.OrderByDescending(v => v.Number).Take(1))
            .Select(i => i.QuestionToQuestionDto(null))
            .ToListAsync(ct);

        return questionDtos;
    }
}