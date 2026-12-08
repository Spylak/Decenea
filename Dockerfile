FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore in its own layer so it is cached until a project file changes.
COPY ["global.json", "nuget.config", "./"]
COPY ["Decenea.WebAPI/Decenea.WebAPI.csproj", "Decenea.WebAPI/"]
COPY ["Decenea.Application/Decenea.Application.csproj", "Decenea.Application/"]
COPY ["Decenea.Infrastructure/Decenea.Infrastructure.csproj", "Decenea.Infrastructure/"]
COPY ["Decenea.Domain/Decenea.Domain.csproj", "Decenea.Domain/"]
COPY ["Decenea.Common/Decenea.Common.csproj", "Decenea.Common/"]
COPY ["Decenea.ServiceDefaults/Decenea.ServiceDefaults.csproj", "Decenea.ServiceDefaults/"]
COPY ["tests/Decenea.UnitTests/Decenea.UnitTests.csproj", "tests/Decenea.UnitTests/"]
RUN dotnet restore "Decenea.WebAPI/Decenea.WebAPI.csproj" \
 && dotnet restore "tests/Decenea.UnitTests/Decenea.UnitTests.csproj"

COPY . .
RUN dotnet test --project "tests/Decenea.UnitTests" -c Release --no-restore
RUN dotnet publish "Decenea.WebAPI/Decenea.WebAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
EXPOSE 8080
WORKDIR /app
COPY --from=build /app/publish .

# The .NET 8+ images ship a non-root "app" user.
USER $APP_UID

ENTRYPOINT ["dotnet", "Decenea.WebAPI.dll"]
