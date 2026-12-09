// Local development: `dotnet run --project Decenea.AppHost` starts PostgreSQL, the Web API and the web app,
// and opens the Aspire dashboard with their logs, traces and metrics.
var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var database = postgres.AddDatabase("decenea", databaseName: "Decenea");

// Generated once and kept in this project's user-secrets, so local accounts survive restarts.
// The pepper is alphanumeric with a length divisible by 4, which makes it valid base64.
var jwtSigningKey = builder.AddParameter("auth-jwt-signing-key",
    new GenerateParameterDefault { MinLength = 64, Special = false }, secret: true, persist: true);
var pepper = builder.AddParameter("auth-pepper",
    new GenerateParameterDefault { MinLength = 44, Special = false }, secret: true, persist: true);

// Catches outgoing email (verification, password reset); its web UI shows every message.
var mailpit = builder.AddContainer("mailpit", "axllent/mailpit", "v1.34.1")
    .WithHttpEndpoint(port: 8025, targetPort: 8025, name: "http")
    .WithEndpoint(targetPort: 1025, name: "smtp", scheme: "tcp");
var smtp = mailpit.GetEndpoint("smtp");

// Images in question text; Azurite emulates Azure Blob Storage locally.
var media = builder.AddAzureStorage("storage")
    .RunAsEmulator(emulator => emulator.WithDataVolume().WithLifetime(ContainerLifetime.Persistent))
    .AddBlobs("media");

var api = builder.AddProject<Projects.Decenea_WebAPI>("webapi", launchProfileName: "Dev")
    .WithReference(database, connectionName: "DeceneaDbConnectionString")
    .WithReference(media)
    .WaitFor(media)
    .WithEnvironment("Auth__JWTSigningKey", jwtSigningKey)
    .WithEnvironment("Auth__Pepper", pepper)
    .WithEnvironment("Email__Host", smtp.Property(EndpointProperty.Host))
    .WithEnvironment("Email__Port", smtp.Property(EndpointProperty.Port))
    .WithEnvironment("Email__UseTls", "false")
    .WithHttpHealthCheck("/health")
    .WaitFor(database)
    .WaitFor(mailpit);

// The web app calls the API at the URL in wwwroot/appsettings.Development.json (http://localhost:5080/api).
var webApp = builder.AddProject<Projects.Decenea_WebApp>("webapp")
    .WaitFor(api);

// Links in emails point at the web app.
api.WithEnvironment("Accounts__WebAppBaseUrl", webApp.GetEndpoint("http"));

builder.Build().Run();
