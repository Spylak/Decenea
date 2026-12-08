using Decenea.Common.Common;
using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Question;

public class QuestionDto : VersionedDto
{
    public string? Id { get; set; }
    public string? UserId { get; set; }
    public string Description { get; set; } = "";
    public string Title { get; set; } = "";
    public int? SecondsToAnswer { get; set; }
    public int? Order { get; set; }
    public double? Weight { get; set; }
    public required QuestionType QuestionType { get; init; }
    public string SerializedQuestionContent { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];

    /// <summary>The question version this content belongs to.</summary>
    public int? VersionNumber { get; set; }
}