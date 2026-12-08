namespace Decenea.Common.Requests.Group;

public class UpdateTestAssignmentRequest
{
    public required string GroupId { get; set; }
    public required string TestId { get; set; }
    public DateTime? OpensAt { get; set; }
    public DateTime? ClosesAt { get; set; }
    public int MaxAttempts { get; set; } = 1;
}
