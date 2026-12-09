using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.TestAggregate;

/// <summary>Each attempt draws <see cref="DrawCount"/> random questions tagged <see cref="Tag"/> from the author's bank.</summary>
public class TestPool : Entity
{
    public const int MaxDrawCount = 100;

    public required string TestId { get; init; }
    public required string Tag { get; init; }
    public int DrawCount { get; init; }

    /// <summary>Points per drawn question; null means <see cref="TestQuestion.DefaultWeight"/>.</summary>
    public double? Weight { get; init; }

    public double EffectiveWeight => Weight ?? TestQuestion.DefaultWeight;
}
