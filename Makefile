STARTUP := ./Decenea.WebAPI/Decenea.WebAPI.csproj
MIGRATIONS := ./Decenea.Infrastructure/Decenea.Infrastructure.csproj

add-migration:
	dotnet ef migrations add $(name) -s $(STARTUP) -p $(MIGRATIONS)

database-update:
	dotnet ef database update -s $(STARTUP) -p $(MIGRATIONS)

remove-migration:
	dotnet ef migrations remove -s $(STARTUP) -p $(MIGRATIONS)

dev-secrets:
	./scripts/setup-dev-secrets.sh

run:
	dotnet run --project Decenea.AppHost
