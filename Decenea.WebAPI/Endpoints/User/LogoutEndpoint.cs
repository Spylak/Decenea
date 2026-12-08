using Decenea.Application.Features.User.Commands.Logout;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.User;
using Decenea.WebAPI.RateLimiting;

namespace Decenea.WebAPI.Endpoints.User;

/// <summary>Revokes the calling device's refresh token. Holding the token is the credential, so no access token is needed.</summary>
public class LogoutEndpoint : Endpoint<LogoutRequest, ApiResponseResult<object>>
{
    public override void Configure()
    {
        Put(RouteConstants.UsersLogout);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<object>> ExecuteAsync(LogoutRequest req, CancellationToken ct)
    {
        var result = await new LogoutCommand(req.RefreshToken).ExecuteAsync(ct);
        return new ApiResponseResult<object>(result.IsError ? null : true, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}
