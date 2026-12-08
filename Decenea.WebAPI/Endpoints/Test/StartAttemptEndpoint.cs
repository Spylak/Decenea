using System.Security.Claims;
using Decenea.Application.Features.Test.Commands.StartAttempt;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Test;

namespace Decenea.WebAPI.Endpoints.Test;

public class StartAttemptEndpoint : Endpoint<StartAttemptRequest, ApiResponseResult<ActiveTestDto>>
{
    public override void Configure() => Post(RouteConstants.TestsStartAttempt);

    public override async Task<ApiResponseResult<ActiveTestDto>> ExecuteAsync(StartAttemptRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        var userEmail = HttpContext.User.FindFirst(ClaimTypes.Email)?.Value;
        if (userId is null || userEmail is null)
            return new ApiResponseResult<ActiveTestDto>(null, true, "Invalid JWT.");

        var result = await new StartAttemptCommand { TestId = req.TestId, UserId = userId, UserEmail = userEmail }.ExecuteAsync(ct);
        return new ApiResponseResult<ActiveTestDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
