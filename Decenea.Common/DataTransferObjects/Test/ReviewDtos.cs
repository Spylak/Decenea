using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Test;

/// <summary>A written answer waiting for (or open to) the author's review.</summary>
public class ReviewItemDto
{
    public required string AnswerId { get; set; }
    public required string AttemptId { get; set; }
    public required string TestId { get; set; }
    public required string TestTitle { get; set; }
    public required string QuestionTitle { get; set; }
    public string QuestionDescription { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public double Weight { get; set; }
    public string Answer { get; set; } = string.Empty;
    public string? Rubric { get; set; }
    public string? TakerEmail { get; set; }
    public string? TakerName { get; set; }
    public DateTime? FinishedAt { get; set; }
    public double? Score { get; set; }
    public string? Comment { get; set; }
}
