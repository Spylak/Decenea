using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Commands.SubmitTest;

public class SubmitTestCommand : ICommand<ErrorOr<TestAttemptDto>>
{
    public required string TestId { get; init; }
    public required string UserId { get; init; }
}
