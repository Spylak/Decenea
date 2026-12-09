using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Question.QuestionTypes;

public class ShortAnswer : QuestionBase
{
    public ShortAnswer() : base(QuestionType.ShortAnswer)
    {
    }

    /// <summary>The taker's answer.</summary>
    public string Answer { get; set; } = string.Empty;

    /// <summary>Answers that earn full credit automatically (trimmed, case-insensitive). Hidden from takers.</summary>
    public List<string> AcceptedAnswers { get; set; } = [];

    /// <summary>Guidance for reviewers. Hidden from takers.</summary>
    public string? Rubric { get; set; }
}

public class LongAnswer : QuestionBase
{
    public LongAnswer() : base(QuestionType.LongAnswer)
    {
    }

    /// <summary>The taker's answer.</summary>
    public string Answer { get; set; } = string.Empty;

    /// <summary>Guidance for reviewers. Hidden from takers.</summary>
    public string? Rubric { get; set; }

    /// <summary>Optional word limit shown to takers.</summary>
    public int? MaxWords { get; set; }
}
