using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.TestAggregate;

public class TestAnswer : AuditableEntity
{
    public required string TestUserId { get; set; }
    public TestUser? TestUser { get; set; }
    public required string QuestionId { get; set; }
    /// <summary>The taker's submission, in the question type's content shape (jsonb).</summary>
    public string SerializedQuestionContent { get; set; } = string.Empty;

    /// <summary>Points earned: the graded fraction times the question's weight. Null until graded.</summary>
    public double? Score { get; set; }
}