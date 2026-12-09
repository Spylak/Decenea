using Decenea.Application.Abstractions.Email;
using Decenea.Application.Abstractions.Messaging;
using Decenea.Domain.Aggregates.UserAggregate;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.Azurite;
using Testcontainers.PostgreSql;

namespace Decenea.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real Web API in memory against a throwaway PostgreSQL container.
/// </summary>
public class DeceneaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SigningKey = "integration-tests-signing-key-0123456789abcdef";
    public const string WebAppOrigin = "https://app.decenea.test";

    public const string BootstrapSuperAdminEmail = "root@decenea.test";

    protected virtual int AuthPermitLimit => 100_000;

    public CapturingEmailSender Emails { get; } = new();

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly AzuriteContainer _blobs = new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite:3.38.0").WithInMemoryPersistence().Build();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _blobs.StartAsync());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        await _blobs.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DeceneaDbConnectionString", _database.GetConnectionString());
        builder.UseSetting("ConnectionStrings:media", _blobs.GetConnectionString());
        builder.UseSetting("Auth:JWTSigningKey", SigningKey);
        builder.UseSetting("Auth:Pepper", Convert.ToBase64String("integration-tests-pepper"u8.ToArray()));
        builder.UseSetting("Cors:AllowedOrigins:0", WebAppOrigin);
        builder.UseSetting("Outbox:IntervalInSeconds", "1");
        builder.UseSetting("Attempts:ExpiryIntervalSeconds", "1");
        builder.UseSetting("Accounts:WebAppBaseUrl", WebAppOrigin);
        builder.UseSetting("Accounts:SuperAdminEmails:0", BootstrapSuperAdminEmail);
        builder.ConfigureTestServices(services =>
        {
            services.AddScoped<IDomainEventHandler<UserRegistered>, CapturingUserRegisteredHandler>();
            services.AddSingleton<IEmailSender>(Emails);
        });
        // Every test client shares one address; keep auth throttling out of the way except where tested.
        builder.UseSetting("RateLimiting:Auth:PermitLimit", AuthPermitLimit.ToString());
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<DeceneaApiFactory>
{
    public const string Name = "api";
}
