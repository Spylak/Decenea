using System.Security.Claims;
using FastEndpoints.Security;

namespace Decenea.Application.Helpers;

public static class AccessTokenFactory
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);

    public static (string Token, DateTime ExpiresAt) Create(Domain.Aggregates.UserAggregate.User user, string signingKey)
    {
        var expiresAt = DateTime.UtcNow.Add(Lifetime);
        var token = JwtBearer.CreateToken(o =>
        {
            o.SigningKey = signingKey;
            o.ExpireAt = expiresAt;
            o.User.Roles.Add(user.Role.ToString());
            o.User.Permissions.Add("Browse");
            o.User.Claims.Add(new("userName", user.UserName ?? user.Email));
            o.User.Claims.Add(new(ClaimTypes.Email, user.Email));
            o.User["userId"] = user.Id;
        });

        return (token, expiresAt);
    }
}
