using Decenea.Application.Features.Test.Authoring;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Test;
using ErrorOr;

namespace Decenea.WebAPI.Endpoints.Test;

internal static class AuthoringResponses
{
    public static ApiResponseResult<T> From<T>(ErrorOr<T> result) where T : class =>
        new(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());

    public static string UserId(this HttpContext context) => context.User.FindFirst("userId")!.Value;

    public static readonly string[] AuthorRoles = [nameof(UserRole.SuperAdmin), nameof(UserRole.Admin), nameof(UserRole.Member)];
}

public class DuplicateTestEndpoint : Endpoint<DuplicateTestRequest, ApiResponseResult<TestDto>>
{
    public override void Configure()
    {
        Post(RouteConstants.TestsDuplicate);
        Roles(AuthoringResponses.AuthorRoles);
    }

    public override async Task<ApiResponseResult<TestDto>> ExecuteAsync(DuplicateTestRequest req, CancellationToken ct) =>
        AuthoringResponses.From(await new DuplicateTestCommand(HttpContext.UserId(), req.TestId).ExecuteAsync(ct));
}

public class PreviewTestEndpoint : Endpoint<GetTestRequest, ApiResponseResult<ActiveTestDto>>
{
    public override void Configure()
    {
        Get(RouteConstants.TestsPreview);
        Roles(AuthoringResponses.AuthorRoles);
    }

    public override async Task<ApiResponseResult<ActiveTestDto>> ExecuteAsync(GetTestRequest req, CancellationToken ct) =>
        AuthoringResponses.From(await new PreviewTestQuery(HttpContext.UserId(), req.Id).ExecuteAsync(ct));
}

public class CheckPreviewAnswersEndpoint : Endpoint<CheckPreviewAnswersRequest, ApiResponseResult<PreviewCheckDto>>
{
    public override void Configure()
    {
        Post(RouteConstants.TestsPreviewCheck);
        Roles(AuthoringResponses.AuthorRoles);
    }

    public override async Task<ApiResponseResult<PreviewCheckDto>> ExecuteAsync(CheckPreviewAnswersRequest req, CancellationToken ct) =>
        AuthoringResponses.From(await new CheckPreviewAnswersCommand(HttpContext.UserId(), req.TestId, req.Answers).ExecuteAsync(ct));
}
