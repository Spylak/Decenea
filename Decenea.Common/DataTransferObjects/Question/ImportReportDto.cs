namespace Decenea.Common.DataTransferObjects.Question;

/// <summary>What an import did. With any error nothing is imported; fix the listed lines and retry.</summary>
public class ImportReportDto
{
    public bool DryRun { get; set; }
    public int Imported { get; set; }
    public int Valid { get; set; }
    public List<string> QuestionIds { get; set; } = [];
    public List<ImportErrorDto> Errors { get; set; } = [];
}

public class ImportErrorDto
{
    public int Line { get; set; }
    public required string Message { get; set; }
}
