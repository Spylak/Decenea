using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Test;

public class TestAttemptDto
{
    public required string Id { get; set; }
    public required string TestId { get; set; }
    public AttemptStatus Status { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime? FinishedAt { get; set; }
}
