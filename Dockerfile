FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["nuget.config", "./"]
COPY ["Decenea.WebAPI/Decenea.WebAPI.csproj", "Decenea.WebAPI/"]
COPY ["Decenea.Application/Decenea.Application.csproj", "Decenea.Application/"]
COPY ["Decenea.Infrastructure/Decenea.Infrastructure.csproj", "Decenea.Infrastructure/"]
COPY ["Decenea.Domain/Decenea.Domain.csproj", "Decenea.Domain/"]
COPY ["Decenea.Common/Decenea.Common.csproj", "Decenea.Common/"]
RUN dotnet restore "Decenea.WebAPI/Decenea.WebAPI.csproj"
COPY . .
RUN dotnet publish "Decenea.WebAPI/Decenea.WebAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
EXPOSE 8080
WORKDIR /app
COPY --from=build /app/publish .

# The .NET 8+ images ship a non-root "app" user.
USER $APP_UID

ENTRYPOINT ["dotnet", "Decenea.WebAPI.dll"]
