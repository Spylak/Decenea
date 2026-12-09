using Decenea.Common.Enums;

using Decenea.Common.DataTransferObjects.Question;

namespace Decenea.Common.Requests.Test;

public class UpdateTestRequest
{
    public required string Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string Version { get; set; }
    public required int MinutesToComplete { get; set; }
    public ResultsVisibility ResultsVisibility { get; set; }
    public DateTime? ResultsReleaseAt { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
    public List<Decenea.Common.DataTransferObjects.Test.QuestionPoolDto> Pools { get; set; } = [];
    public List<QuestionDto>? Questions { get; set; }
}