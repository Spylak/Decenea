using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.Test;

/// <summary>A test assigned to the current user, with its window and the user's progress.</summary>
public class AssignedTestDto
{
    public required string TestId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public int MinutesToComplete { get; set; }
    public TestAvailability Availability { get; set; }
    public DateTime? OpensAt { get; set; }
    public DateTime? ClosesAt { get; set; }
    public int MaxAttempts { get; set; }
    public int AttemptsUsed { get; set; }
    public AttemptStatus LatestAttemptStatus { get; set; }
    public bool CanStart { get; set; }
    public bool CanContinue { get; set; }
}
