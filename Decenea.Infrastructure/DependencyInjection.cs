using System.Text;
using Dapper;
using Decenea.Application.Abstractions.DataAccess;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Options;
using Decenea.Application.Abstractions.Email;
using Decenea.Infrastructure.Attempts;
using Decenea.Infrastructure.Email;
using Decenea.Infrastructure.Outbox;
using Decenea.Infrastructure.Persistence;
using Decenea.Infrastructure.Persistence.DataAccess;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Quartz;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Decenea.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddSecrets(services, configuration);

        AddEmail(services, configuration);

        AddMedia(services, configuration);

        AddPersistence(services, configuration);

        AddAuthentication(services, configuration);

        AddBackgroundJobs(services, configuration);

        return services;
    }

    private static void AddSecrets(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.SectionName))
            .Validate(o => !AuthOptions.Validate(o).Any(),
                "Auth secrets are missing or invalid. Set Auth:JWTSigningKey and Auth:Pepper " +
                "via user-secrets (development) or environment variables (Auth__JWTSigningKey, Auth__Pepper).")
            .ValidateOnStart();
    }

    /// <summary>Blob storage from ConnectionStrings:media (Aspire sets it for the Azurite emulator).</summary>
    private static void AddMedia(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("media");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddSingleton<Application.Abstractions.Media.IMediaStorage, Media.UnconfiguredMediaStorage>();
            return;
        }

        services.AddSingleton(new Azure.Storage.Blobs.BlobServiceClient(connectionString));
        services.AddSingleton<Application.Abstractions.Media.IMediaStorage, Media.BlobMediaStorage>();
    }

    private static void AddEmail(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<AccountOptions>(configuration.GetSection(AccountOptions.SectionName));

        if (string.IsNullOrWhiteSpace(configuration[$"{EmailOptions.SectionName}:{nameof(EmailOptions.Host)}"]))
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        else
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DeceneaDbConnectionString");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:DeceneaDbConnectionString is missing. Set it via user-secrets (development) " +
                "or the ConnectionStrings__DeceneaDbConnectionString environment variable.");

        services.AddDbContext<DeceneaDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IDeceneaDbContext, DeceneaDbContext>();
        services.AddScoped<Application.Abstractions.Queries.IQuestionBank, QuestionSearch>();

        services.AddHealthChecks()
            .AddDbContextCheck<DeceneaDbContext>("database");

        services.AddSingleton<ISqlConnectionFactory>(_ =>
            new SqlConnectionFactory(connectionString));

        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
    }

    private static void AddAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddAuthentication(o => o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                var signingKey = configuration[$"{AuthOptions.SectionName}:{nameof(AuthOptions.JWTSigningKey)}"] ?? string.Empty;
                SecurityKey key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(signingKey));

                //set defaults
                o.TokenValidationParameters.IssuerSigningKey = key;
                o.TokenValidationParameters.ValidateIssuerSigningKey = true;
                o.TokenValidationParameters.ValidateLifetime = true;
                o.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(60);
                o.TokenValidationParameters.ValidAudience = null;
                o.TokenValidationParameters.ValidateAudience = false;
                o.TokenValidationParameters.ValidIssuer = null;
                o.TokenValidationParameters.ValidateIssuer = false;

                //correct any user mistake
                o.TokenValidationParameters.ValidateAudience = o.TokenValidationParameters.ValidAudience is not null;
                o.TokenValidationParameters.ValidateIssuer = o.TokenValidationParameters.ValidIssuer is not null;
            });
    }
    private static void AddBackgroundJobs(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OutboxOptions>(configuration.GetSection("Outbox"));
        services.Configure<AttemptExpiryOptions>(configuration.GetSection(AttemptExpiryOptions.SectionName));

        services.AddQuartz(quartz =>
        {
            var jobKey = new JobKey(nameof(ProcessOutboxMessagesJob));
            quartz.AddJob<ProcessOutboxMessagesJob>(job => job.WithIdentity(jobKey));
            quartz.AddTrigger<ProcessOutboxMessagesJob>((sp, trigger) =>
            {
                var outboxOptions = sp.GetRequiredService<IOptions<OutboxOptions>>().Value;
                trigger
                    .ForJob(jobKey)
                    .WithSimpleSchedule(schedule => schedule
                        .WithInterval(TimeSpan.FromSeconds(outboxOptions.IntervalInSeconds))
                        .RepeatForever());
            });

            var expiryKey = new JobKey(nameof(ExpireAttemptsJob));
            quartz.AddJob<ExpireAttemptsJob>(job => job.WithIdentity(expiryKey));
            quartz.AddTrigger<ExpireAttemptsJob>((sp, trigger) =>
            {
                var expiryOptions = sp.GetRequiredService<IOptions<AttemptExpiryOptions>>().Value;
                trigger
                    .ForJob(expiryKey)
                    .WithSimpleSchedule(schedule => schedule
                        .WithInterval(TimeSpan.FromSeconds(expiryOptions.ExpiryIntervalSeconds))
                        .RepeatForever());
            });
        });

        services.AddQuartzHostedService(opt =>
        {
            opt.WaitForJobsToComplete = true;
        });
    }

    public static async Task ExecuteInfrastructureOnStartup(this WebApplication app)
    {
        // Fail fast on missing or invalid secrets before touching the database.
        _ = app.Services.GetRequiredService<IOptions<AuthOptions>>().Value;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DeceneaDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            await db.Database.MigrateAsync();
        }
    }
}