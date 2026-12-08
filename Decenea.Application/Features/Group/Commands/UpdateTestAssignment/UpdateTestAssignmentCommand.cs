using Decenea.Common.DataTransferObjects.Group;
using FastEndpoints;

namespace Decenea.Application.Features.Group.Commands.UpdateTestAssignment;

public class UpdateTestAssignmentCommand : ICommand<ErrorOr<TestAssignmentDto>>
{
    public required string GroupId { get; init; }
    public required string TestId { get; init; }
    public DateTime? OpensAt { get; init; }
    public DateTime? ClosesAt { get; init; }
    public int MaxAttempts { get; init; }
    public required string UserId { get; init; }
    public required string UserEmail { get; init; }
}
