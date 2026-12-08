using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.Auth;
using Decenea.Common.Requests.User;
using Refit;

namespace Decenea.Common.Apis;

[Headers("Content-Type: application/json")]
public interface IAuthApi
{
    [Put(RouteConstants.UsersLogin)]
    Task<ApiResponseResult<LoginUserResponse>> Login([Body] LoginUserRequest request);

    [Put(RouteConstants.UsersLogout)]
    Task<ApiResponseResult<object>> Logout([Body] LogoutRequest request);

    [Post(RouteConstants.UsersVerifyEmail)]
    Task<ApiResponseResult<object>> VerifyEmail([Body] VerifyEmailRequest request);

    [Post(RouteConstants.UsersResendVerification)]
    Task<ApiResponseResult<object>> ResendVerification([Body] EmailRequest request);

    [Post(RouteConstants.UsersForgotPassword)]
    Task<ApiResponseResult<object>> ForgotPassword([Body] EmailRequest request);

    [Post(RouteConstants.UsersResetPassword)]
    Task<ApiResponseResult<object>> ResetPassword([Body] ResetPasswordRequest request);

    [Put(RouteConstants.UsersRegenerateAuthTokens)]
    Task<ApiResponseResult<AuthTokensResponse>> RefreshToken([Body] RegenerateAuthTokensRequest request);
}