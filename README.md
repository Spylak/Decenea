# Decenea

Online test authoring and test-taking platform.

## Run locally

Requires the .NET 10 SDK and Docker.

```sh
dotnet run --project Decenea.AppHost
```

This starts PostgreSQL, the Web API (http://localhost:5080) and the web app (http://localhost:5120), and opens the Aspire dashboard with their logs, traces and metrics. The JWT signing key and password pepper are generated on first run and kept in the AppHost's user-secrets.
