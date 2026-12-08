using System.Security.Claims;
using Decenea.Application.Features.Group.Commands.UpdateTestAssignment;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Group;

namespace Decenea.WebAPI.Endpoints.Group;

public class UpdateTestAssignmentEndpoint : Endpoint<UpdateTestAssignmentRequest, ApiResponseResult<TestAssignmentDto>>
{
    public override void Configure()
    {
        Put(RouteConstants.GroupsUpdateTestAssignment);
        Roles(nameof(UserRole.SuperAdmin), nameof(UserRole.Admin), nameof(UserRole.Member));
    }

    public override async Task<ApiResponseResult<TestAssignmentDto>> ExecuteAsync(UpdateTestAssignmentRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")?.Value;
        var userEmail = HttpContext.User.FindFirst(ClaimTypes.Email)?.Value;
        if (userId is null || userEmail is null)
            return new ApiResponseResult<TestAssignmentDto>(null, true, "Invalid JWT.");

        var result = await new UpdateTestAssignmentCommand
        {
            GroupId = req.GroupId,
            TestId = req.TestId,
            OpensAt = req.OpensAt,
            ClosesAt = req.ClosesAt,
            MaxAttempts = req.MaxAttempts,
            UserId = userId,
            UserEmail = userEmail
        }.ExecuteAsync(ct);
        return new ApiResponseResult<TestAssignmentDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
