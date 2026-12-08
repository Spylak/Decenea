using Decenea.Application.Features.Question.Bank;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.Question;

namespace Decenea.WebAPI.Endpoints.Question;

public class SearchQuestionBankEndpoint : Endpoint<QuestionBankRequest, ApiResponseResult<QuestionBankDto>>
{
    public override void Configure()
    {
        Get(RouteConstants.QuestionsBank);
        Roles(UserRoleExtensions.GetAuthorizedRoles());
    }

    public override async Task<ApiResponseResult<QuestionBankDto>> ExecuteAsync(QuestionBankRequest req, CancellationToken ct)
    {
        var userId = HttpContext.User.FindFirst("userId")!.Value;
        var tags = (req.Tags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var result = await new SearchQuestionBankQuery(userId, req.Search, tags, req.Skip, req.Take).ExecuteAsync(ct);
        return new ApiResponseResult<QuestionBankDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}

public class SetQuestionTagsEndpoint : Endpoint<SetQuestionTagsRequest, ApiResponseResult<QuestionDto>>
{
    public override void Configure()
    {
        Put(RouteConstants.QuestionsTags);
        Roles(UserRoleExtensions.GetAuthorizedRoles());
    }

    public override async Task<ApiResponseResult<QuestionDto>> ExecuteAsync(SetQuestionTagsRequest req, CancellationToken ct)
    {
        var result = await new SetQuestionTagsCommand(HttpContext.User.FindFirst("userId")!.Value, req.QuestionId, req.Tags).ExecuteAsync(ct);
        return new ApiResponseResult<QuestionDto>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}

public class GetQuestionVersionsEndpoint : Endpoint<GetQuestionRequest, ApiResponseResult<List<QuestionVersionDto>>>
{
    public override void Configure()
    {
        Get(RouteConstants.QuestionsVersions);
        Roles(UserRoleExtensions.GetAuthorizedRoles());
    }

    public override async Task<ApiResponseResult<List<QuestionVersionDto>>> ExecuteAsync(GetQuestionRequest req, CancellationToken ct)
    {
        var result = await new GetQuestionVersionsQuery(HttpContext.User.FindFirst("userId")!.Value, req.QuestionId).ExecuteAsync(ct);
        return new ApiResponseResult<List<QuestionVersionDto>>(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
