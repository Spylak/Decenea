using Decenea.Application.Features.Account.ChangePassword;
using Decenea.Application.Features.Account.ChangeUserRole;
using Decenea.Application.Features.Account.ForgotPassword;
using Decenea.Application.Features.Account.GetProfile;
using Decenea.Application.Features.Account.ResendVerification;
using Decenea.Application.Features.Account.ResetPassword;
using Decenea.Application.Features.Account.UpdateProfile;
using Decenea.Application.Features.Account.VerifyEmail;
using Decenea.Common.Common;
using Decenea.Common.Constants;
using Decenea.Common.DataTransferObjects.User;
using Decenea.Common.Enums;
using Decenea.Common.Extensions;
using Decenea.Common.Requests.User;
using Decenea.WebAPI.RateLimiting;
using ErrorOr;

namespace Decenea.WebAPI.Endpoints.User;

internal static class AccountResponses
{
    public static ApiResponseResult<object> Ok(ErrorOr<Success> result) =>
        new(result.IsError ? null : true, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());

    public static ApiResponseResult<UserDto> User(ErrorOr<UserDto> result) =>
        new(result.IsError ? null : result.Value, result.IsError, result.ErrorsOrEmptyList.ToErrorDictionary());

    public static string? UserId(this HttpContext context) => context.User.FindFirst("userId")?.Value;
}

public class VerifyEmailEndpoint : Endpoint<VerifyEmailRequest, ApiResponseResult<object>>
{
    public override void Configure()
    {
        Post(RouteConstants.UsersVerifyEmail);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<object>> ExecuteAsync(VerifyEmailRequest req, CancellationToken ct) =>
        AccountResponses.Ok(await new VerifyEmailCommand(req.UserId, req.Token).ExecuteAsync(ct));
}

public class ResendVerificationEndpoint : Endpoint<EmailRequest, ApiResponseResult<object>>
{
    public override void Configure()
    {
        Post(RouteConstants.UsersResendVerification);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<object>> ExecuteAsync(EmailRequest req, CancellationToken ct) =>
        AccountResponses.Ok(await new ResendVerificationCommand(req.Email).ExecuteAsync(ct));
}

public class ForgotPasswordEndpoint : Endpoint<EmailRequest, ApiResponseResult<object>>
{
    public override void Configure()
    {
        Post(RouteConstants.UsersForgotPassword);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<object>> ExecuteAsync(EmailRequest req, CancellationToken ct) =>
        AccountResponses.Ok(await new ForgotPasswordCommand(req.Email).ExecuteAsync(ct));
}

public class ResetPasswordEndpoint : Endpoint<ResetPasswordRequest, ApiResponseResult<object>>
{
    public override void Configure()
    {
        Post(RouteConstants.UsersResetPassword);
        AllowAnonymous();
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<object>> ExecuteAsync(ResetPasswordRequest req, CancellationToken ct) =>
        AccountResponses.Ok(await new ResetPasswordCommand(req.UserId, req.Token, req.NewPassword).ExecuteAsync(ct));
}

public class GetMeEndpoint : EndpointWithoutRequest<ApiResponseResult<UserDto>>
{
    public override void Configure() => Get(RouteConstants.UsersMe);

    public override async Task<ApiResponseResult<UserDto>> ExecuteAsync(CancellationToken ct) =>
        HttpContext.UserId() is { } userId
            ? AccountResponses.User(await new GetProfileQuery(userId).ExecuteAsync(ct))
            : new ApiResponseResult<UserDto>(null, true, "Invalid JWT.");
}

/// <summary>Updates the caller's own profile; the user is always taken from the token.</summary>
public class UpdateMeEndpoint : Endpoint<UpdateProfileRequest, ApiResponseResult<UserDto>>
{
    public override void Configure() => Put(RouteConstants.UsersMe);

    public override async Task<ApiResponseResult<UserDto>> ExecuteAsync(UpdateProfileRequest req, CancellationToken ct)
    {
        if (HttpContext.UserId() is not { } userId)
            return new ApiResponseResult<UserDto>(null, true, "Invalid JWT.");

        return AccountResponses.User(await new UpdateProfileCommand
        {
            UserId = userId,
            Version = req.Version,
            FirstName = req.FirstName,
            MiddleName = req.MiddleName,
            LastName = req.LastName,
            UserName = req.UserName,
            PhoneNumber = req.PhoneNumber
        }.ExecuteAsync(ct));
    }
}

public class ChangePasswordEndpoint : Endpoint<ChangePasswordRequest, ApiResponseResult<object>>
{
    public override void Configure()
    {
        Post(RouteConstants.UsersChangePassword);
        Options(x => x.RequireRateLimiting(AuthRateLimiting.PolicyName));
    }

    public override async Task<ApiResponseResult<object>> ExecuteAsync(ChangePasswordRequest req, CancellationToken ct) =>
        HttpContext.UserId() is { } userId
            ? AccountResponses.Ok(await new ChangePasswordCommand(userId, req.CurrentPassword, req.NewPassword).ExecuteAsync(ct))
            : new ApiResponseResult<object>(null, true, "Invalid JWT.");
}

public class ChangeUserRoleEndpoint : Endpoint<ChangeUserRoleRequest, ApiResponseResult<UserDto>>
{
    public override void Configure()
    {
        Put(RouteConstants.UsersChangeRole);
        Roles(nameof(UserRole.Admin), nameof(UserRole.SuperAdmin));
    }

    public override async Task<ApiResponseResult<UserDto>> ExecuteAsync(ChangeUserRoleRequest req, CancellationToken ct) =>
        HttpContext.UserId() is { } userId
            ? AccountResponses.User(await new ChangeUserRoleCommand(userId, req.UserId, req.Role).ExecuteAsync(ct))
            : new ApiResponseResult<UserDto>(null, true, "Invalid JWT.");
}
