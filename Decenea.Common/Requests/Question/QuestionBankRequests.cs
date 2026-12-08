namespace Decenea.Common.Requests.Question;

public class QuestionBankRequest
{
    /// <summary>Words, "phrases" or -exclusions, matched against title and description.</summary>
    public string? Search { get; set; }

    /// <summary>Comma-separated; a question must have all of them.</summary>
    public string? Tags { get; set; }

    public int Skip { get; set; }
    public int Take { get; set; } = 50;
}

public class SetQuestionTagsRequest
{
    public required string QuestionId { get; set; }
    public List<string> Tags { get; set; } = [];
}
