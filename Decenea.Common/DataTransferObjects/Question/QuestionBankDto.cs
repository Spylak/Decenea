namespace Decenea.Common.DataTransferObjects.Question;

public class QuestionBankDto
{
    public int Total { get; set; }
    public List<QuestionDto> Items { get; set; } = [];
}

public class QuestionVersionDto
{
    public int Number { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsCurrent { get; set; }
}
