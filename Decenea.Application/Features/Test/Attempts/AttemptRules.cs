using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;

namespace Decenea.Application.Features.Test.Attempts;

/// <summary>Who may start an attempt at a test, and under which assignment.</summary>
public static class AttemptRules
{
    public static Error NotAssigned => Error.NotFound(description: "Test not found.");
    public static Error NotOpen(DateTime? opensAt) => Error.Forbidden("Test.NotOpen", $"This test opens at {opensAt:u}.");
    public static Error Closed => Error.Forbidden("Test.Closed", "This test is closed.");
    public static Error NoAttemptsLeft => Error.Forbidden("Test.NoAttemptsLeft", "You have used all your attempts at this test.");
    public static Error AttemptInProgress => Error.Conflict("Test.AttemptInProgress", "Finish your current attempt first.");

    public static IQueryable<TestGroup> ForMember(this IQueryable<TestGroup> assignments, string testId, string email) =>
        assignments.Where(tg => tg.TestId == testId && tg.Group!.GroupMembers.Any(m => m.GroupUserEmail == email));

    /// <summary>
    /// The assignment that applies now when a member is in several groups: the open one with the most attempts
    /// (then the latest close), otherwise the next to open, otherwise the last to close.
    /// </summary>
    public static TestGroup? Effective(IEnumerable<TestGroup> assignments, DateTime nowUtc)
    {
        var all = assignments.ToList();
        return all.Where(a => a.AvailabilityAt(nowUtc) == TestAvailability.Open)
                   .OrderByDescending(a => a.MaxAttempts).ThenByDescending(a => a.ClosesAt ?? DateTime.MaxValue).FirstOrDefault()
               ?? all.Where(a => a.AvailabilityAt(nowUtc) == TestAvailability.Upcoming).OrderBy(a => a.OpensAt).FirstOrDefault()
               ?? all.OrderByDescending(a => a.ClosesAt).FirstOrDefault();
    }

    /// <summary>
    /// Whether a new attempt may start. Authors can always preview their own tests. Returns the assignment the
    /// attempt runs under (null for authors) so its closing time can cap the attempt.
    /// </summary>
    public static ErrorOr<TestGroup?> CanStart(bool isAuthor, IReadOnlyCollection<TestGroup> assignments,
        IReadOnlyCollection<TestUser> attempts, DateTime nowUtc)
    {
        if (attempts.Any(a => a.IsOpen))
            return AttemptInProgress;
        if (isAuthor)
            return (TestGroup?)null;

        var assignment = Effective(assignments, nowUtc);
        if (assignment is null)
            return NotAssigned;

        return assignment.AvailabilityAt(nowUtc) switch
        {
            TestAvailability.Upcoming => NotOpen(assignment.OpensAt),
            TestAvailability.Closed => Closed,
            _ when attempts.Count >= assignment.MaxAttempts => NoAttemptsLeft,
            _ => assignment
        };
    }

    public static TestUser? Latest(this IEnumerable<TestUser> attempts) => attempts.MaxBy(a => a.AttemptNumber);
}
