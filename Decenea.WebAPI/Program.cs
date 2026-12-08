global using FastEndpoints;
using Decenea.Application;
using Decenea.Infrastructure;
using Decenea.Infrastructure.Middleware;
using Decenea.WebAPI.ExceptionHandling;
using Decenea.WebAPI.RateLimiting;
using FastEndpoints.Swagger;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog writes to the console and forwards every event to the remaining providers, which after
// ClearProviders is only OpenTelemetry (added by the service defaults), so logs reach the Aspire dashboard.
builder.Logging.ClearProviders();
builder.AddServiceDefaults();
builder.Services.AddSerilog((_, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console(),
    writeToProviders: true);

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddNpgsql())
    .WithMetrics(metrics => metrics.AddMeter("Npgsql"));

builder.Services
    .AddFastEndpoints()
    .AddInfrastructure(builder.Configuration)
    .AddAuthorization()
    .AddApplication();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddAuthRateLimiting(builder.Configuration);

builder.Services.SwaggerDocument();
const string webAppCorsPolicy = "WebApp";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    // The web app authenticates with a bearer header, so no credentials (cookies) are allowed cross-origin.
    options.AddPolicy(webAppCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnostics, httpContext) =>
    {
        diagnostics.Set("UserId", httpContext.User.FindFirst("userId")?.Value);
        diagnostics.Set("ClientIp", httpContext.Connection.RemoteIpAddress?.ToString());
    };
});
if (allowedOrigins.Length == 0)
    Log.Warning("No Cors:AllowedOrigins configured; browsers on other origins cannot call the API");
app.UseCors(webAppCorsPolicy);
await app.ExecuteInfrastructureOnStartup();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseFastEndpoints(c =>
{
    c.Endpoints.RoutePrefix = "api";
});
app.UseSwaggerGen();
app.MapDefaultEndpoints();
app.UseMiddleware<HttpContextMiddleware>();

app.Run();
public partial class Program;
