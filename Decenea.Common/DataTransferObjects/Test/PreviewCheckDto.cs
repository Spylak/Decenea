namespace Decenea.Common.DataTransferObjects.Test;

/// <summary>Scores for a preview; nothing is stored.</summary>
public class PreviewCheckDto
{
    public double Score { get; set; }
    public double MaxScore { get; set; }
    public List<PreviewQuestionScoreDto> Questions { get; set; } = [];
}

public class PreviewQuestionScoreDto
{
    public required string QuestionId { get; set; }
    public double Score { get; set; }
    public double Weight { get; set; }
}
