using Decenea.Application.Features.User.Commands.RegenerateAuthTokens;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Auth;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.User;
using Decenea.WebAPI.RateLimiting;


namespace Decenea.WebAPI.Endpoints.User;

public class RegenerateAuthTokensEndpoint : Endpoint<RegenerateAuthTokensRequest, ApiResponseResult<AuthTokensResponse>>
{
    public override void Configure()
    {
        Put(RouteConstants.UsersRegenerateAuthTokens);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<AuthTokensResponse>> ExecuteAsync(RegenerateAuthTokensRequest req,
        CancellationToken ct)
    {
        var result = await new RegenerateAuthTokensCommand(req.RefreshToken, HttpContext.Request.Headers.UserAgent.ToString()).ExecuteAsync(ct);
        return new ApiResponseResult<AuthTokensResponse>(result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}