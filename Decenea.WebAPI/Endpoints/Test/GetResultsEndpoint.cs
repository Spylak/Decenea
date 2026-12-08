using Decenea.Application.Features.Test.Results;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Test;

namespace Decenea.WebAPI.Endpoints.Test;

public class GetResultsEndpoint : Endpoint<GetResultsRequest, ApiResponseResult<AttemptResultDto>>
{
    public override void Configure() => Get(RouteConstants.TestsResults);

    public override async Task<ApiResponseResult<AttemptResultDto>> ExecuteAsync(GetResultsRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        if (userId is null)
            return new ApiResponseResult<AttemptResultDto>(null, true, "Invalid JWT.");

        var result = await new GetResultsQuery { TestId = req.Id, UserId = userId, Attempt = req.Attempt }.ExecuteAsync(ct);
        return new ApiResponseResult<AttemptResultDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
