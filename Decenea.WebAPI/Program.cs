global using FastEndpoints;
using Decenea.Application;
using Decenea.Infrastructure;
using Decenea.Infrastructure.Middleware;
using Decenea.WebAPI.ExceptionHandling;
using FastEndpoints.Swagger;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.SwaggerDocument();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        b =>
        {
            b.AllowAnyHeader()
                .AllowAnyMethod()
                .SetIsOriginAllowed(host => true)
                .AllowCredentials();
        });
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors("AllowAll");
await app.ExecuteInfrastructureOnStartup();
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints(c =>
{
    c.Endpoints.RoutePrefix = "api";
});
app.UseSwaggerGen();
app.UseMiddleware<HttpContextMiddleware>();

app.Run();
public partial class Program;
