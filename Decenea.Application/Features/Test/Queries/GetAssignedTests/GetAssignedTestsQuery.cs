using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Queries.GetAssignedTests;

public class GetAssignedTestsQuery : ICommand<ErrorOr<List<AssignedTestDto>>>
{
    public required string UserId { get; init; }
    public required string UserEmail { get; init; }
}
