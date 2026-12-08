using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Results;

public class GetResultsQuery : ICommand<ErrorOr<AttemptResultDto>>
{
    public required string TestId { get; init; }
    public required string UserId { get; init; }
    public int? Attempt { get; init; }
}
