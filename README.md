# Decenea

Decenea is a platform for writing tests and taking them online. Authors build tests from nine question types (multiple choice, fill in the blank, dropdowns, ordering, drag and drop and more), assign them to groups of people, and set a time limit. Takers open an assigned test, answer within the limit, and their answers are stored per question.

Grading, results and the rest of the roadmap are tracked in the [milestones](https://github.com/Spylak/Decenea/milestones).

## Run locally

Requires the .NET 10 SDK and Docker.

```sh
dotnet run --project Decenea.AppHost
```

This starts PostgreSQL, Azurite (blob storage for images), Mailpit, the Web API (http://localhost:5080, Swagger at `/swagger`) and the web app (http://localhost:5120), and opens the Aspire dashboard with their logs, traces and metrics. The JWT signing key and password pepper are generated on first run and kept in the AppHost's user-secrets, and the database runs in a persistent container with a data volume.

New accounts are Guests until they confirm their email address; confirming makes them Members, who can create tests and groups. The AppHost runs [Mailpit](https://mailpit.axllent.org) at http://localhost:8025, which catches every outgoing email, so you can open verification and password reset links there. To get an administrator, put your address in `Accounts:SuperAdminEmails` (user-secrets of the Web API) before verifying it.

### Without Aspire

Run PostgreSQL yourself, store the API's secrets once, then start both projects:

```sh
./scripts/setup-dev-secrets.sh "Host=localhost;Port=5432;Username=postgres;Password=<password>;Database=Decenea"
dotnet run --project Decenea.WebAPI --launch-profile Dev
dotnet run --project Decenea.WebApp
```

The API applies pending migrations at startup.

## Configuration

Secrets are never committed. In development they come from user-secrets; in other environments from environment variables (`Section__Key`). The API refuses to start when a secret is missing or invalid.

| Setting | Used by | Notes |
| --- | --- | --- |
| `ConnectionStrings:DeceneaDbConnectionString` | API | PostgreSQL connection string. |
| `Auth:JWTSigningKey` | API | At least 32 characters. |
| `Auth:Pepper` | API | Base64. Changing it invalidates every stored password. |
| `Cors:AllowedOrigins` | API | Origins allowed to call the API from a browser. None by default. |
| `RateLimiting:Auth:PermitLimit`, `WindowSeconds` | API | Throttle for login, register and token refresh per client IP (default 10 per 60 s). |
| `Email:Host`, `Port`, `UseTls`, `Username`, `Password`, `FromAddress` | API | Any SMTP provider. Without a host, emails are only logged (`Email:LogBodies` includes their links, for development). |
| `Accounts:WebAppBaseUrl` | API | Base of the links in verification and password reset emails. |
| `Accounts:SuperAdminEmails` | API | Addresses that become super admins when they verify, to bootstrap administration. |
| `ConnectionStrings:media` | API | Azure Blob Storage connection string for images in question text. Without it, image uploads are refused. |
| `Api:BaseUrl` | Web app | In `wwwroot/appsettings.{Environment}.json`. A relative value resolves against the web app's origin. |

See [Docker.md](Docker.md) for running the API image.

## Architecture

The backend follows Clean Architecture. Dependencies point inwards: WebAPI → Infrastructure → Application → Domain → Common.

| Project | Responsibility |
| --- | --- |
| `Decenea.Common` | Contracts shared with the web app: DTOs, requests, enums, route constants and the Refit API interfaces. |
| `Decenea.Domain` | Aggregates (`Test`, `Question`, `Group`, `User`) and their rules, such as attempt timing and lockout. |
| `Decenea.Application` | One command or query handler per use case, run through the FastEndpoints command bus. Handlers return `ErrorOr` results. |
| `Decenea.Infrastructure` | EF Core `DbContext` for PostgreSQL, migrations, auditing, JWT authentication, the Quartz outbox job and health checks. |
| `Decenea.WebAPI` | FastEndpoints endpoints under `/api`, exception handling, CORS, rate limiting and request logging. |
| `Decenea.WebApp` | Blazor WebAssembly client using MudBlazor, calling the API through the Refit interfaces in `Decenea.Common`. |
| `Decenea.ServiceDefaults` | OpenTelemetry, health checks, service discovery and HTTP resilience shared by services. |
| `Decenea.AppHost` | .NET Aspire orchestration for local development. |

A request flows from a Blazor page through a Refit client to an endpoint, which builds a command and executes it. The handler loads aggregates through `IDeceneaDbContext`, changes them, and saves. On save the context stamps audit fields, writes an audit log entry, and rotates each modified entity's `Version`. `Version` is the optimistic-concurrency token that clients send back on updates.

Every response body is an `ApiResponseResult<T>` with `data`, `isError` and `messages`. Unexpected exceptions become a 500 ProblemDetails body that carries the same `isError`/`messages` fields, with no exception details.

## Tests

```sh
dotnet test --project tests/Decenea.UnitTests        # domain and application rules
dotnet test --project tests/Decenea.WebApp.Tests     # bUnit tests for the question-type components
dotnet test --project tests/Decenea.IntegrationTests # the real API against PostgreSQL in Docker (Testcontainers)
```

Integration tests drive the API through the same Refit contracts the web app uses and cover the full flow: register, log in, create a test, assign it to a group, take it and edit answers.

CI (`.github/workflows/ci.yml`) builds in Release, checks formatting with `dotnet format --verify-no-changes`, checks that the EF model has no changes missing a migration, runs all three test projects, and builds the Docker image.

## Database migrations

```sh
make add-migration name=<Name>
make database-update
```

`dotnet-ef` is pinned in `dotnet-tools.json`; run `dotnet tool restore` once.

## License

See [LICENSE.txt](LICENSE.txt).
