using Decenea.Common.Enums;
using Decenea.Common.DataTransferObjects.Answer;

namespace Decenea.Common.DataTransferObjects.Test;

public class ActiveTestDto : BaseTestDto
{
    public List<TestAnswerDto> TestAnswers { get; set; } = [];

    /// <summary>UTC deadline for the requesting user's attempt; null when the test has no time limit.</summary>
    public DateTime? EndTime { get; set; }

    /// <summary>Seconds left at response time, computed on the server so client clock skew does not matter.</summary>
    public int? SecondsRemaining { get; set; }

    /// <summary>The requesting user's attempt; once it is Submitted or Expired, answers are locked.</summary>
    public AttemptStatus Status { get; set; }

    public DateTime? FinishedAt { get; set; }

    public int AttemptNumber { get; set; }
    public int AttemptsUsed { get; set; }

    /// <summary>Attempts allowed by the assignment; null when unlimited (the author previewing).</summary>
    public int? MaxAttempts { get; set; }

    public bool CanStartNewAttempt { get; set; }
    public DateTime? OpensAt { get; set; }
    public DateTime? ClosesAt { get; set; }
}