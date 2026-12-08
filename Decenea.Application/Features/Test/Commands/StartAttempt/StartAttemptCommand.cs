using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Commands.StartAttempt;

public class StartAttemptCommand : ICommand<ErrorOr<ActiveTestDto>>
{
    public required string TestId { get; init; }
    public required string UserId { get; init; }
    public required string UserEmail { get; init; }
}
