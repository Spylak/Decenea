using Decenea.Application.Features.User.Commands.RegisterUser;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.User;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.User;
using Decenea.WebAPI.RateLimiting;


namespace Decenea.WebAPI.Endpoints.User;

public class RegisterUserEndpoint : Endpoint<RegisterUserRequest, ApiResponseResult<RegistrationResponse>>
{
    public override void Configure()
    {
        Post(RouteConstants.UsersRegister);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<RegistrationResponse>> ExecuteAsync(RegisterUserRequest req, CancellationToken ct)
    {
        var result = await new RegisterUserCommand(req.Email,
            req.UserName,
            req.FirstName,
            req.LastName,
            req.MiddleName,
            req.PhoneNumber,
            req.Password).ExecuteAsync(ct);

        return new ApiResponseResult<RegistrationResponse>(result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());
    }
}