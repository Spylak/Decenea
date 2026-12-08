using Decenea.Application.Abstractions.Queries;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using Question = Decenea.Domain.Aggregates.QuestionAggregate.Question;

namespace Decenea.Infrastructure.Persistence;

internal sealed class QuestionSearch(DeceneaDbContext dbContext) : IQuestionBank
{
    public const string SearchVectorColumn = "SearchVector";

    public async Task<QuestionBankPage> SearchAsync(QuestionBankFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.Set<Question>()
            .AsNoTracking()
            .Where(q => q.UserId == filter.UserId && q.ArchivedAt == null);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // websearch syntax: words, "phrases", -exclusions.
            query = query.Where(q => EF.Property<NpgsqlTsVector>(q, SearchVectorColumn)
                .Matches(EF.Functions.WebSearchToTsQuery("simple", filter.Search)));
        }

        foreach (var tag in filter.Tags)
            query = query.Where(q => q.Tags.Contains(tag));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(q => q.Versions.OrderByDescending(v => v.Number).Take(1))
            .OrderByDescending(q => q.LastModifiedByTimestampUtc)
            .Skip(filter.Skip)
            .Take(filter.Take)
            .ToListAsync(cancellationToken);

        return new QuestionBankPage(items, total);
    }
}
