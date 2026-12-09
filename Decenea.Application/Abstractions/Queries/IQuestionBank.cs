namespace Decenea.Application.Abstractions.Queries;

public sealed record QuestionBankFilter(string UserId, string? Search, IReadOnlyCollection<string> Tags, int Skip, int Take);

public sealed record QuestionBankPage(IReadOnlyList<Domain.Aggregates.QuestionAggregate.Question> Items, int Total);

/// <summary>Searches an author's question bank (full-text and tags). Implemented with PostgreSQL full-text search.</summary>
public interface IQuestionBank
{
    Task<QuestionBankPage> SearchAsync(QuestionBankFilter filter, CancellationToken cancellationToken);
}
