using System.Security.Claims;
using Decenea.Application.Features.Test.Queries.GetAssignedTests;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Extensions;

namespace Decenea.WebAPI.Endpoints.Test;

public class GetAssignedTestsEndpoint : EndpointWithoutRequest<ApiResponseResult<List<AssignedTestDto>>>
{
    public override void Configure() => Get(RouteConstants.TestsAssigned);

    public override async Task<ApiResponseResult<List<AssignedTestDto>>> ExecuteAsync(CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        var userEmail = HttpContext.User.FindFirst(ClaimTypes.Email)?.Value;
        if (userId is null || userEmail is null)
            return new ApiResponseResult<List<AssignedTestDto>>(null, true, "Invalid JWT.");

        var result = await new GetAssignedTestsQuery { UserId = userId, UserEmail = userEmail }.ExecuteAsync(ct);
        return new ApiResponseResult<List<AssignedTestDto>>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
