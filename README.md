# VK Masale

Centralized spice business management system. ASP.NET Core .NET 10, SQL Server, modular monolith. All feature development is on development.

## F001 — run locally

Install .NET 10 SDK.
```sh
dotnet build VKMasale.slnx
dotnet run --project src/VKMasale.Web -- --urls http://localhost:5080
```
Open http://localhost:5080/health.

For the optional local SQL diagnostic, configure a development SQL Server database using .NET user secrets:
```sh
dotnet user-secrets set "ConnectionStrings:VKMasaleDb" "<local connection string>" --project src/VKMasale.Web
dotnet run --project src/VKMasale.Web -- --check-db
```
Alternatively set ConnectionStrings__VKMasaleDb in the deployment environment or provide a secured deployment configuration. Never commit credentials. Liveness does not imply database readiness.

See [development standards](docs/DEVELOPMENT.md) and [feature tracker](docs/FEATURES.md).
