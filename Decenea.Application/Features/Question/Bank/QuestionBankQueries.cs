using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Abstractions.Queries;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Question;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Question.Bank;

public record SearchQuestionBankQuery(string UserId, string? Search, IReadOnlyCollection<string> Tags, int Skip, int Take)
    : ICommand<ErrorOr<QuestionBankDto>>;

public class SearchQuestionBankQueryHandler(IQuestionBank bank) : ICommandHandler<SearchQuestionBankQuery, ErrorOr<QuestionBankDto>>
{
    public const int MaxPageSize = 200;

    public async Task<ErrorOr<QuestionBankDto>> ExecuteAsync(SearchQuestionBankQuery query, CancellationToken ct)
    {
        var page = await bank.SearchAsync(new QuestionBankFilter(query.UserId, query.Search?.Trim(),
            Domain.Aggregates.QuestionAggregate.Question.NormalizeTags(query.Tags),
            Math.Max(0, query.Skip), Math.Clamp(query.Take, 1, MaxPageSize)), ct);

        return new QuestionBankDto { Total = page.Total, Items = page.Items.Select(q => q.QuestionToQuestionDto()).ToList() };
    }
}

public record SetQuestionTagsCommand(string UserId, string QuestionId, IReadOnlyCollection<string> Tags) : ICommand<ErrorOr<QuestionDto>>;

public class SetQuestionTagsCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<SetQuestionTagsCommand, ErrorOr<QuestionDto>>
{
    public async Task<ErrorOr<QuestionDto>> ExecuteAsync(SetQuestionTagsCommand command, CancellationToken ct)
    {
        var question = await dbContext.Set<Domain.Aggregates.QuestionAggregate.Question>()
            .Include(q => q.Versions.OrderByDescending(v => v.Number).Take(1))
            .FirstOrDefaultAsync(q => q.Id == command.QuestionId && q.UserId == command.UserId && q.ArchivedAt == null, ct);
        if (question is null)
            return Error.NotFound("Question.NotFound", "Question not found.");

        question.SetTags(command.Tags);
        dbContext.ModifiedBy = command.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : question.QuestionToQuestionDto();
    }
}

public record GetQuestionVersionsQuery(string UserId, string QuestionId) : ICommand<ErrorOr<List<QuestionVersionDto>>>;

public class GetQuestionVersionsQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetQuestionVersionsQuery, ErrorOr<List<QuestionVersionDto>>>
{
    public async Task<ErrorOr<List<QuestionVersionDto>>> ExecuteAsync(GetQuestionVersionsQuery query, CancellationToken ct)
    {
        var question = await dbContext.Set<Domain.Aggregates.QuestionAggregate.Question>()
            .AsNoTracking()
            .Include(q => q.Versions)
            .FirstOrDefaultAsync(q => q.Id == query.QuestionId && q.UserId == query.UserId, ct);
        if (question is null)
            return Error.NotFound("Question.NotFound", "Question not found.");

        return question.Versions
            .OrderByDescending(v => v.Number)
            .Select(v => new QuestionVersionDto
            {
                Number = v.Number,
                Title = v.Title,
                Description = v.Description,
                CreatedAt = v.CreatedByTimestampUtc,
                IsCurrent = v.Number == question.CurrentVersionNumber
            })
            .ToList();
    }
}
