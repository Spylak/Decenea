using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Results;

public class GetGradebookQuery : ICommand<ErrorOr<GradebookDto>>
{
    public required string TestId { get; init; }
    public required string UserId { get; init; }
}
