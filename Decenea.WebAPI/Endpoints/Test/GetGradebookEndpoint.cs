using Decenea.Application.Features.Test.Results;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Test;

namespace Decenea.WebAPI.Endpoints.Test;

public class GetGradebookEndpoint : Endpoint<GetTestRequest, ApiResponseResult<GradebookDto>>
{
    public override void Configure()
    {
        Get(RouteConstants.TestsGradebook);
        Roles(nameof(UserRole.SuperAdmin), nameof(UserRole.Admin), nameof(UserRole.Member));
    }

    public override async Task<ApiResponseResult<GradebookDto>> ExecuteAsync(GetTestRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        if (userId is null)
            return new ApiResponseResult<GradebookDto>(null, true, "Invalid JWT.");

        var result = await new GetGradebookQuery { TestId = req.Id, UserId = userId }.ExecuteAsync(ct);
        return new ApiResponseResult<GradebookDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
