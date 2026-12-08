using System.Security.Claims;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Common.DataTransferObjects.Auth;
using Decenea.Domain.Helpers;
using FastEndpoints;
using FastEndpoints.Security;
using Microsoft.EntityFrameworkCore;
using Decenea.Application.Options;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.User.Commands.LoginUser;

public class LoginUserCommandHandler : ICommandHandler<LoginUserCommand, ErrorOr<LoginUserResponse>>
{
    /// <summary>Same response for an unknown email and a wrong password, so accounts cannot be enumerated.</summary>
    public static readonly Error InvalidCredentials =
        Error.Failure(code: "Auth.InvalidCredentials", description: "Invalid email or password.");

    // A well-formed salt+hash that matches no password; verifying against it costs the same as a real check.
    private static readonly string UnknownUserHash = Convert.ToBase64String(new byte[128]);

    private readonly IDeceneaDbContext _dbContext;
    private readonly AuthOptions _authOptions;
    public LoginUserCommandHandler(IDeceneaDbContext dbContext, IOptions<AuthOptions> authOptions)
    {
        _dbContext = dbContext;
        _authOptions = authOptions.Value;
    }
    public async Task<ErrorOr<LoginUserResponse>> ExecuteAsync(LoginUserCommand command, CancellationToken cancellationToken)
    {
        var loginUserResponse = new LoginUserResponse();
        
        var user = await _dbContext.Set<Domain.Aggregates.UserAggregate.User>()
            .FirstOrDefaultAsync(i=> i.Email == command.Email, cancellationToken);
        
        if (user is null)
        {
            CheckPassword(command.Password, UnknownUserHash);
            return InvalidCredentials;
        }

        var now = DateTime.UtcNow;
        if (user.IsLockedOut(now))
            return Error.Failure(description: "User is locked.");
        
        _dbContext.ModifiedBy = user.Id;

        var passCheck = CheckPassword(command.Password, user.PasswordHash);
        
        if (passCheck.IsError)
        {
            user.RegisterFailedLogin(now);
            // The credentials error is what the caller needs, even if recording the failure conflicts.
            await _dbContext.SaveChangesAsync(cancellationToken);
            return InvalidCredentials;
        }

        user.RegisterSuccessfulLogin();

        var (jwtToken, accessTokenExpiryTime) = AccessTokenFactory.Create(user, _authOptions.JWTSigningKey);
        
        if (command.RememberMe)
        {
            var refreshToken = AuthTokenHelper.GenerateRefreshToken();
            loginUserResponse.AuthTokensResponse.RefreshToken = refreshToken.RefreshToken;
            loginUserResponse.AuthTokensResponse.RefreshTokenExpiryTime = refreshToken.RefreshTokenExpiryTime;
            user.RefreshToken = refreshToken.RefreshToken;
            user.RefreshTokenExpiryTime = refreshToken.RefreshTokenExpiryTime;
        }
        
        loginUserResponse.AuthTokensResponse.AccessToken = jwtToken;
        loginUserResponse.AuthTokensResponse.AccessTokenExpiryTime = accessTokenExpiryTime;
        
        var result = await _dbContext.SaveChangesAsync(cancellationToken);

        if (result.IsError)
            return result.Errors;
        
        return loginUserResponse;
    }
    
    private ErrorOr<bool> CheckPassword(string password,
        string passwordHash)
    {
        var passwordHelper = new PasswordHelper(_authOptions.PepperBytes);
        
        if (!passwordHelper.VerifyPassword(password, passwordHash))
        {
            return Error.Failure(description: "Credentials don't match.");
        }

        return true;
    }
}