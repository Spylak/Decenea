using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Test;

/// <summary>A taker's result for one attempt. Scores and answers are empty until results are released.</summary>
public class AttemptResultDto
{
    public required string TestId { get; set; }
    public required string Title { get; set; }
    public int AttemptNumber { get; set; }
    public AttemptStatus Status { get; set; }
    public DateTime? FinishedAt { get; set; }

    /// <summary>False until the attempt is graded and the release time has passed.</summary>
    public bool Released { get; set; }

    /// <summary>Written answers still waiting for the author's review; results are released once this reaches 0.</summary>
    public int PendingReviews { get; set; }
    public DateTime? ReleaseAt { get; set; }

    public double? Score { get; set; }
    public double? MaxScore { get; set; }
    public double? Percentage { get; set; }
    public ResultsVisibility Visibility { get; set; }
    public List<QuestionResultDto> Questions { get; set; } = [];
}

public class QuestionResultDto
{
    public required string QuestionId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public double Weight { get; set; }
    public double? Score { get; set; }

    /// <summary>The taker's submission, or null if unanswered.</summary>
    public string? YourAnswer { get; set; }

    /// <summary>The answer key; only when the test shows correct answers.</summary>
    public string? CorrectAnswer { get; set; }

    /// <summary>The reviewer's feedback on a written answer.</summary>
    public string? ReviewerComment { get; set; }
}
