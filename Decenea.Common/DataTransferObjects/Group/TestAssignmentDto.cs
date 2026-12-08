namespace Decenea.Common.DataTransferObjects.Group;

public class TestAssignmentDto
{
    public required string TestId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? OpensAt { get; set; }
    public DateTime? ClosesAt { get; set; }
    public int MaxAttempts { get; set; } = 1;
}
