using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Test;

/// <summary>Every assigned member's best attempt at a test, with per-question scores.</summary>
public class GradebookDto
{
    public required string TestId { get; set; }
    public required string Title { get; set; }
    public double MaxScore { get; set; }
    public List<GradebookQuestionDto> Questions { get; set; } = [];
    public List<GradebookRowDto> Rows { get; set; } = [];
}

public class GradebookQuestionDto
{
    public required string QuestionId { get; set; }
    public required string Title { get; set; }
    public double Weight { get; set; }

    /// <summary>Average score across graded attempts shown in the gradebook.</summary>
    public double? AverageScore { get; set; }
}

public class GradebookRowDto
{
    public required string Email { get; set; }
    public string? UserId { get; set; }
    public string? Name { get; set; }
    public AttemptStatus Status { get; set; }
    public int AttemptsUsed { get; set; }
    public int? AttemptNumber { get; set; }
    public double? Score { get; set; }
    public double? Percentage { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int PendingReviews { get; set; }
    public Dictionary<string, double?> QuestionScores { get; set; } = [];
}
