using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.TestAggregate;

/// <summary>A user's attempt at a test.</summary>
public class TestUser : AuditableEntity
{
    /// <summary>Allowance for network latency when the final answers arrive right at the deadline.</summary>
    public static readonly TimeSpan SubmissionGracePeriod = TimeSpan.FromSeconds(30);

    public required string UserId { get; set; }
    public User? User { get; set; }
    public required string TestId { get; set; }
    public Test? Test { get; set; }
    public List<TestAnswer> TestAnswers { get; set; } = new();

    public DateTime? StartTime { get; set; }
    public DateTime EndTime { get; set; } = DateTime.MaxValue;

    public bool HasTimeLimit => EndTime != DateTime.MaxValue;

    /// <summary>Starts an attempt now; it ends after <paramref name="minutesToComplete"/> (no limit when zero or less).</summary>
    public static TestUser Start(string userId, string testId, DateTime startTimeUtc, int minutesToComplete)
    {
        // PostgreSQL keeps microseconds; truncate so the deadline in the first response equals the stored one.
        startTimeUtc = new DateTime(startTimeUtc.Ticks - startTimeUtc.Ticks % TimeSpan.TicksPerMicrosecond, startTimeUtc.Kind);

        return new TestUser
        {
            UserId = userId,
            TestId = testId,
            StartTime = startTimeUtc,
            EndTime = minutesToComplete > 0 ? startTimeUtc.AddMinutes(minutesToComplete) : DateTime.MaxValue
        };
    }

    public bool AcceptsAnswersAt(DateTime nowUtc) =>
        !HasTimeLimit || nowUtc <= EndTime.Add(SubmissionGracePeriod);

    public int? SecondsRemainingAt(DateTime nowUtc) =>
        HasTimeLimit ? (int)Math.Max(0, Math.Ceiling((EndTime - nowUtc).TotalSeconds)) : null;
}
