using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.UserAggregate;
using ErrorOr;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.TestAggregate;

/// <summary>A user's attempt at a test.</summary>
public class TestUser : AuditableEntity, IHasDomainEvents
{
    /// <summary>Allowance for network latency when the final answers arrive right at the deadline.</summary>
    public static readonly TimeSpan SubmissionGracePeriod = TimeSpan.FromSeconds(30);

    public required string UserId { get; set; }
    public User? User { get; set; }
    public required string TestId { get; set; }
    public Test? Test { get; set; }
    public List<TestAnswer> TestAnswers { get; set; } = new();

    /// <summary>The questions this attempt was given, in order. Fixed when the attempt starts.</summary>
    public List<AttemptQuestion> Paper { get; set; } = [];

    /// <summary>Fixes the attempt's questions: each version with its weight, in the given order.</summary>
    public void SetPaper(IEnumerable<(QuestionAggregate.QuestionVersion Version, double Weight, string Content)> questions)
    {
        Paper = questions.Select((q, position) => new AttemptQuestion
        {
            TestUserId = Id,
            QuestionId = q.Version.QuestionId,
            QuestionVersionId = q.Version.Id,
            QuestionVersion = q.Version,
            Position = position,
            Weight = q.Weight,
            SerializedContent = q.Content
        }).ToList();
    }

    /// <summary>1 for the first attempt at a test, then 2, 3, ... up to the assignment's limit.</summary>
    public int AttemptNumber { get; set; } = 1;

    public DateTime? StartTime { get; set; }
    public DateTime EndTime { get; set; } = DateTime.MaxValue;
    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;

    /// <summary>When the attempt was submitted, or its deadline if it expired.</summary>
    public DateTime? FinishedAt { get; set; }

    public bool IsOpen => Status == AttemptStatus.InProgress;

    public double? Score { get; set; }
    public double? MaxScore { get; set; }
    /// <summary>When every answer had a score; results are only released after this.</summary>
    public DateTime? GradedAt { get; set; }
    public bool IsGraded => GradedAt is not null;

    /// <summary>When automatic grading ran; answers needing review may still be pending.</summary>
    public DateTime? AutoGradedAt { get; set; }

    public int PendingReviews => TestAnswers.Count(a => a.NeedsReview);

    /// <summary>
    /// Scores every question on the attempt's paper against the version it was given; unanswered questions
    /// earn 0. The paper must be loaded with its question versions.
    /// </summary>
    public void Grade(DateTime nowUtc)
    {
        if (IsOpen)
            throw new InvalidOperationException("An attempt is graded only after it finishes.");

        double score = 0, maxScore = 0;
        foreach (var paperQuestion in Paper)
        {
            var weight = paperQuestion.Weight;
            maxScore += weight;

            var answer = TestAnswers.FirstOrDefault(a => a.QuestionId == paperQuestion.QuestionId);
            var version = paperQuestion.QuestionVersion;
            if (answer is null || version is null)
                continue;

            var fraction = Grading.AnswerGrader.Evaluate(version.QuestionType, version.SerializedAnsweredContent,
                answer.SerializedQuestionContent);
            answer.NeedsReview = fraction is null;
            answer.Score = fraction is { } f ? Math.Round(f * weight, 4) : null;
            score += answer.Score ?? 0;
        }

        Score = Math.Round(score, 4);
        MaxScore = maxScore;
        AutoGradedAt = nowUtc;
        GradedAt = PendingReviews == 0 ? nowUtc : null;
    }

    /// <summary>
    /// Scores a reviewed answer (0 to the question's weight) with an optional comment. When the last review is in,
    /// the attempt's total is final. Reviewed answers can be re-scored.
    /// </summary>
    public ErrorOr<Success> Review(string answerId, double points, string? comment, string reviewerId, DateTime nowUtc)
    {
        if (AutoGradedAt is null)
            return Error.Conflict("Review.NotGraded", "The attempt hasn't been graded yet.");

        var answer = TestAnswers.FirstOrDefault(a => a.Id == answerId);
        var paperQuestion = answer is null ? null : Paper.FirstOrDefault(p => p.QuestionId == answer.QuestionId);
        if (answer is null || paperQuestion?.QuestionVersion is null)
            return Error.NotFound("Review.NotFound", "Answer not found.");
        if (paperQuestion.QuestionVersion.QuestionType is not (QuestionType.ShortAnswer or QuestionType.LongAnswer))
            return Error.Validation("Review.AutoGraded", "Only written answers are reviewed.");
        if (points < 0 || points > paperQuestion.Weight)
            return Error.Validation("Review.Score", $"The score must be between 0 and {paperQuestion.Weight}.");

        answer.Score = Math.Round(points, 4);
        answer.NeedsReview = false;
        answer.ReviewerComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        answer.ReviewedBy = reviewerId;
        answer.ReviewedAt = nowUtc;

        Score = Math.Round(TestAnswers.Sum(a => a.Score ?? 0), 4);
        if (PendingReviews == 0)
            GradedAt ??= nowUtc;
        return Result.Success;
    }

    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();

    public static readonly Error AttemptClosed =
        Error.Conflict("Test.AttemptClosed", "This attempt is already finished.");

    public static readonly Error TimeUp =
        Error.Forbidden("Test.TimeUp", "The time limit for this test has passed.");

    public bool HasTimeLimit => EndTime != DateTime.MaxValue;

    /// <summary>Starts an attempt now; it ends after <paramref name="minutesToComplete"/> (no limit when zero or less).</summary>
    /// <summary>
    /// Starts attempt <paramref name="attemptNumber"/>. It ends after <paramref name="minutesToComplete"/> (no limit when
    /// zero or less) or when the assignment closes, whichever comes first.
    /// </summary>
    public static TestUser Start(string userId, string testId, DateTime startTimeUtc, int minutesToComplete,
        int attemptNumber = 1, DateTime? closesAtUtc = null)
    {
        // PostgreSQL keeps microseconds; truncate so the deadline in the first response equals the stored one.
        startTimeUtc = new DateTime(startTimeUtc.Ticks - startTimeUtc.Ticks % TimeSpan.TicksPerMicrosecond, startTimeUtc.Kind);

        return new TestUser
        {
            UserId = userId,
            TestId = testId,
            StartTime = startTimeUtc,
            AttemptNumber = attemptNumber,
            EndTime = Earliest(minutesToComplete > 0 ? startTimeUtc.AddMinutes(minutesToComplete) : DateTime.MaxValue, closesAtUtc)
        };
    }

    private static DateTime Earliest(DateTime deadline, DateTime? closesAtUtc) =>
        closesAtUtc is { } closes && closes < deadline ? closes : deadline;

    public bool AcceptsAnswersAt(DateTime nowUtc) =>
        IsOpen && !IsOverdueAt(nowUtc);

    private bool IsOverdueAt(DateTime nowUtc) =>
        HasTimeLimit && nowUtc > EndTime.Add(SubmissionGracePeriod);

    /// <summary>Locks the attempt; no answers are accepted afterwards.</summary>
    public ErrorOr<Success> Submit(DateTime nowUtc)
    {
        if (ExpireIfOverdue(nowUtc))
            return TimeUp;
        if (!IsOpen)
            return AttemptClosed;

        Finish(AttemptStatus.Submitted, nowUtc);
        return Result.Success;
    }

    /// <summary>Closes an open attempt whose deadline (plus grace) has passed. Returns true if it changed.</summary>
    public bool ExpireIfOverdue(DateTime nowUtc)
    {
        if (!IsOpen || !IsOverdueAt(nowUtc))
            return false;

        Finish(AttemptStatus.Expired, EndTime);
        return true;
    }

    private void Finish(AttemptStatus status, DateTime finishedAt)
    {
        Status = status;
        FinishedAt = finishedAt;
        _domainEvents.Add(new TestAttemptFinished(TestId, UserId, Id, status));
    }

    public int? SecondsRemainingAt(DateTime nowUtc) =>
        HasTimeLimit ? (int)Math.Max(0, Math.Ceiling((EndTime - nowUtc).TotalSeconds)) : null;
}
