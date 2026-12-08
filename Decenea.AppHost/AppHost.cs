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

var api = builder.AddProject<Projects.Decenea_WebAPI>("webapi", launchProfileName: "Dev")
    .WithReference(database, connectionName: "DeceneaDbConnectionString")
    .WithEnvironment("Auth__JWTSigningKey", jwtSigningKey)
    .WithEnvironment("Auth__Pepper", pepper)
    .WithHttpHealthCheck("/health")
    .WaitFor(database);

// The web app calls the API at the URL in wwwroot/appsettings.Development.json (http://localhost:5080/api).
builder.AddProject<Projects.Decenea_WebApp>("webapp")
    .WaitFor(api);

builder.Build().Run();
