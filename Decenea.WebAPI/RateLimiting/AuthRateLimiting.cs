using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Decenea.WebAPI.RateLimiting;

public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    /// <summary>Requests allowed per client IP within one window.</summary>
    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Throttles login, registration and token refresh per client IP to slow down credential stuffing.
/// Behind a reverse proxy, configure forwarded headers so the client IP is the real one.
/// </summary>
public static class AuthRateLimiting
{
    public const string PolicyName = "auth";
    public const string TooManyRequestsMessage = "Too many attempts. Please wait a moment and try again.";

    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AuthRateLimitOptions.SectionName).Get<AuthRateLimitOptions>() ?? new();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(PolicyName, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.PermitLimit,
                        Window = TimeSpan.FromSeconds(options.WindowSeconds),
                        QueueLimit = 0
                    }));

            limiter.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                // Same shape as other errors: ProblemDetails that also reads as an ApiResponseResult.
                await response.WriteAsJsonAsync(new Dictionary<string, object>
                {
                    ["type"] = "https://tools.ietf.org/html/rfc6585#section-4",
                    ["title"] = TooManyRequestsMessage,
                    ["status"] = StatusCodes.Status429TooManyRequests,
                    ["isError"] = true,
                    ["messages"] = new Dictionary<string, string> { ["Auth.TooManyRequests"] = TooManyRequestsMessage }
                }, options: null, contentType: "application/problem+json", cancellationToken);
            };
        });

        return services;
    }
}
