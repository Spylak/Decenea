namespace Decenea.Common.Requests.Question;

public class ImportQuestionsRequest
{
    /// <summary>"csv" or "gift".</summary>
    public required string Format { get; set; }
    public required string Content { get; set; }

    /// <summary>Comma-separated tags added to every imported question.</summary>
    public string? Tags { get; set; }

    /// <summary>Validate and report without saving.</summary>
    public bool DryRun { get; set; }
}

public class ExportQuestionsRequest
{
    /// <summary>"csv" or "gift".</summary>
    public string Format { get; set; } = "csv";

    /// <summary>Comma-separated; only questions with all of these tags.</summary>
    public string? Tags { get; set; }
}
