using Decenea.Application.Features.Test.Commands.SubmitTest;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Test;

namespace Decenea.WebAPI.Endpoints.Test;

public class SubmitTestEndpoint : Endpoint<SubmitTestRequest, ApiResponseResult<TestAttemptDto>>
{
    public override void Configure()
    {
        Post(RouteConstants.TestsSubmit);
    }

    public override async Task<ApiResponseResult<TestAttemptDto>> ExecuteAsync(SubmitTestRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        if (userId is null)
            return new ApiResponseResult<TestAttemptDto>(null, true, "Invalid JWT.");

        var result = await new SubmitTestCommand { TestId = req.TestId, UserId = userId }.ExecuteAsync(ct);
        return new ApiResponseResult<TestAttemptDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
