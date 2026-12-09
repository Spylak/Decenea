using Decenea.Application.Features.Test.Reviews;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Requests.Test;

namespace Decenea.WebAPI.Endpoints.Test;

public class GetReviewQueueEndpoint : Endpoint<ReviewQueueRequest, ApiResponseResult<List<ReviewItemDto>>>
{
    public override void Configure()
    {
        Get(RouteConstants.TestsReviewQueue);
        Roles(AuthoringResponses.AuthorRoles);
    }

    public override async Task<ApiResponseResult<List<ReviewItemDto>>> ExecuteAsync(ReviewQueueRequest req, CancellationToken ct) =>
        AuthoringResponses.From(await new GetReviewQueueQuery(HttpContext.UserId(), req.TestId).ExecuteAsync(ct));
}

public class ReviewAnswerEndpoint : Endpoint<ReviewAnswerRequest, ApiResponseResult<ReviewItemDto>>
{
    public override void Configure()
    {
        Post(RouteConstants.TestsReview);
        Roles(AuthoringResponses.AuthorRoles);
    }

    public override async Task<ApiResponseResult<ReviewItemDto>> ExecuteAsync(ReviewAnswerRequest req, CancellationToken ct) =>
        AuthoringResponses.From(await new ReviewAnswerCommand(HttpContext.UserId(), req.AnswerId, req.Score, req.Comment).ExecuteAsync(ct));
}
