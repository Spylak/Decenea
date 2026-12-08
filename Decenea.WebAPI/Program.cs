global using FastEndpoints;
using Decenea.Application;
using Decenea.Infrastructure;
using Decenea.Infrastructure.Middleware;
using Decenea.WebAPI.ExceptionHandling;
using Decenea.WebAPI.RateLimiting;
using FastEndpoints.Swagger;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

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
