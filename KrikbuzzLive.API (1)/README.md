# KrikbuzzLive.API

ASP.NET Core Web API (.NET 10) backend for Krikbuzz Live. Phase 1: project foundation.

## Architecture
`Controller → Service → Repository → AppDbContext (EF Core, SQL Server)`

- `Controllers/` HTTP only · `Services/` business logic · `Repositories/` data access (interfaces and implementations separated)
- `DTOs/` API contracts (entities are never exposed) · `DAL/AppDbContext.cs` EF Core context
- `Configuration/` DI, CORS and DB extension methods · `Middleware/` global exception handling
- `Hubs/`, `Security/`, `BackgroundServices/`, `Helpers/`, `Models/` hold only `.gitkeep` placeholders for later phases

Phase 1 exposes only `GET /api/health` and has no business tables.

## Prerequisites
- Windows 11, Visual Studio Community 2026 (ASP.NET workload), .NET 10 SDK
- SQL Server Developer Edition + SSMS

## NuGet packages
- Microsoft.EntityFrameworkCore.SqlServer 10.0.0
- Microsoft.EntityFrameworkCore.Design 10.0.0
- Swashbuckle.AspNetCore 9.0.6

## SQL Server setup
`appsettings.json` uses Windows authentication on the default instance:

```
Server=localhost;Database=KrikbuzzLiveDB;Trusted_Connection=True;TrustServerCertificate=True
```

For a named instance use `Server=localhost\SQLEXPRESS;...` (check the name in the SSMS connect dialog).
For SQL logins never commit passwords. Use user secrets:

```
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=KrikbuzzLiveDB;User Id=...;Password=...;TrustServerCertificate=True"
```

In production set the `ConnectionStrings__DefaultConnection` environment variable.

## EF Core migrations
```
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --output-dir DAL/Migrations
dotnet ef database update
```
Or in Visual Studio's Package Manager Console: `Add-Migration InitialCreate -OutputDir DAL/Migrations`, then `Update-Database`.
Refresh Databases in SSMS and confirm `KrikbuzzLiveDB` exists. It only contains `__EFMigrationsHistory` until feature tables are added.

## Run
Open `KrikbuzzLive.API.slnx` in Visual Studio, choose the **https** profile, press F5.
- API: https://localhost:7149 (http://localhost:5149)
- Swagger: https://localhost:7149/swagger
- Health: `curl -k https://localhost:7149/api/health` returns `{"status":"ok"}`

Trust the dev certificate once: `dotnet dev-certs https --trust`.

## CORS
Policy `AngularClientPolicy` allows `http://localhost:4200` (configurable in `Cors:AllowedOrigins`), explicit methods and headers, no credentials.
