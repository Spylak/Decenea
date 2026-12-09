using Decenea.Common.DataTransferObjects.Answer;

namespace Decenea.Common.Requests.Test;

public class DuplicateTestRequest
{
    public required string TestId { get; set; }
}

public class CheckPreviewAnswersRequest
{
    public required string TestId { get; set; }
    public List<TestAnswerDto> Answers { get; set; } = [];
}
