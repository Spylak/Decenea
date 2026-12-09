using Decenea.Common.Enums;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.QuestionAggregate;

/// <summary>
/// An immutable snapshot of a question. Editing a question adds a version; attempts keep pointing at the
/// version they were given, so later edits never change past results.
/// </summary>
public class QuestionVersion : AuditableEntity
{
    public required string QuestionId { get; init; }
    public Question? Question { get; init; }
    public int Number { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public QuestionType QuestionType { get; init; }

    /// <summary>What takers see (jsonb).</summary>
    public required string SerializedUnAnsweredContent { get; init; }

    /// <summary>The answer key (jsonb).</summary>
    public required string SerializedAnsweredContent { get; init; }
}
