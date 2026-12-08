using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.GroupAggregate;
using Decenea.Domain.Common;
using ErrorOr;

namespace Decenea.Domain.Aggregates.TestAggregate;

/// <summary>A test assigned to a group, with the window in which members can take it.</summary>
public class TestGroup : LinkingTable
{
    public const int MaxAttemptsLimit = 100;

    public required string GroupId { get; set; }
    public Group? Group { get; set; }
    public required string TestId { get; set; }
    public Test? Test { get; set; }

    /// <summary>When members can start; null means immediately.</summary>
    public DateTime? OpensAt { get; set; }

    /// <summary>When the window closes; null means never. Attempts in progress end at this time.</summary>
    public DateTime? ClosesAt { get; set; }

    /// <summary>How many attempts each member may make.</summary>
    public int MaxAttempts { get; set; } = 1;

    public TestAvailability AvailabilityAt(DateTime nowUtc) =>
        OpensAt is { } opens && nowUtc < opens ? TestAvailability.Upcoming
        : ClosesAt is { } closes && nowUtc > closes ? TestAvailability.Closed
        : TestAvailability.Open;

    public ErrorOr<Success> Configure(DateTime? opensAt, DateTime? closesAt, int maxAttempts)
    {
        var errors = new List<Error>();
        if (opensAt is { } o && closesAt is { } c && c <= o)
            errors.Add(Error.Validation("Assignment.Window", "The closing time must be after the opening time."));
        if (maxAttempts is < 1 or > MaxAttemptsLimit)
            errors.Add(Error.Validation("Assignment.MaxAttempts", $"Max attempts must be between 1 and {MaxAttemptsLimit}."));
        if (errors.Count > 0)
            return errors;

        OpensAt = opensAt;
        ClosesAt = closesAt;
        MaxAttempts = maxAttempts;
        return Result.Success;
    }

    public static TestGroup Create(string groupId, string testId)
    {
        var testGroup = new TestGroup()
        {
            GroupId = groupId,
            TestId = testId
        };

        return testGroup;
    }
}
