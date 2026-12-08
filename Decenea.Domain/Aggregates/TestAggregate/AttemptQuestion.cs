using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.TestAggregate;

/// <summary>
/// One question on an attempt's paper: the exact version shown, where it appeared and what it was worth.
/// Answers, grading and results use the paper, never the test's current questions.
/// </summary>
public class AttemptQuestion : Entity
{
    public required string TestUserId { get; init; }
    public TestUser? TestUser { get; init; }
    public required string QuestionId { get; init; }
    public required string QuestionVersionId { get; init; }
    public QuestionVersion? QuestionVersion { get; set; }
    public int Position { get; init; }
    public double Weight { get; init; }

    /// <summary>The taker-facing content as shown in this attempt (jsonb).</summary>
    public required string SerializedContent { get; init; }
}
