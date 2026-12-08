using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.User;
using Decenea.Common.Requests.User;
using Refit;

namespace Decenea.Common.Apis;

[Headers("Content-Type: application/json")]
public interface IUserApi
{
    [Post(RouteConstants.UsersRegister)]
    [Headers("AllowAnonymous: true")]
    Task<ApiResponseResult<RegistrationResponse>> Register([Body] RegisterUserRequest request);

    [Get(RouteConstants.UsersMe)]
    Task<ApiResponseResult<UserDto>> GetMe();

    [Put(RouteConstants.UsersMe)]
    Task<ApiResponseResult<UserDto>> UpdateMe([Body] UpdateProfileRequest request);

    [Post(RouteConstants.UsersChangePassword)]
    Task<ApiResponseResult<object>> ChangePassword([Body] ChangePasswordRequest request);

    [Get(RouteConstants.UsersGetMany)]
    Task<ApiResponseResult<List<UserDto>>> GetMany();

    [Put(RouteConstants.UsersChangeRole)]
    Task<ApiResponseResult<UserDto>> ChangeRole([Body] ChangeUserRoleRequest request);
}