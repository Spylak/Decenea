#!/usr/bin/env bash
# Stores freshly generated development secrets for Decenea.WebAPI in dotnet user-secrets.
# Usage: ./scripts/setup-dev-secrets.sh [postgres-connection-string]
# Note: changing the pepper invalidates password hashes created with the previous pepper.
set -euo pipefail

PROJECT="$(dirname "$0")/../Decenea.WebAPI/Decenea.WebAPI.csproj"
CONNECTION_STRING="${1:-Host=localhost;Port=5432;Username=postgres;Password=postgres;Database=Decenea;}"

SIGNING_KEY="$(openssl rand -base64 48)"
PEPPER="$(openssl rand -base64 32)"

dotnet user-secrets set "Auth:JWTSigningKey" "$SIGNING_KEY" --project "$PROJECT" >/dev/null
dotnet user-secrets set "Auth:Pepper" "$PEPPER" --project "$PROJECT" >/dev/null
dotnet user-secrets set "ConnectionStrings:DeceneaDbConnectionString" "$CONNECTION_STRING" --project "$PROJECT" >/dev/null

echo "Development secrets stored for Decenea.WebAPI (dotnet user-secrets list --project $PROJECT)."
