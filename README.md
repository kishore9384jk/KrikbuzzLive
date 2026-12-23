# Krikbuzz Live — Full project

This archive contains two independent project folders:

- Frontend: tested Angular 22 client (pages, services, models and proxy).
- Backend: latest .NET 10 Clean Architecture backend, EF Core SQL Server migrations, JWT Bearer / JWKS, service layer, repositories and tests.

No older single-project backend, dependencies, build files, signing keys or real credentials are bundled.

## 1. Start the backend

Install .NET 10 SDK and SQL Server Express. Open Backend/Krikbuzz.Live.Backend.sln in Visual Studio (choose Krikbuzz.Live.API as startup project), or use PowerShell:

```powershell
cd Backend
dotnet restore --locked-mode
dotnet build
cd Krikbuzz.Live.API
dotnet user-secrets set "Admin:Email" "your-admin@example.com"
dotnet user-secrets set "Admin:Password" "<your strong password>"
dotnet user-secrets set "Gemini:ApiKey" "<your actual key>"
dotnet user-secrets set "Gemini:Model" "<an available model ID>"
dotnet dev-certs https --trust
dotnet run --launch-profile Krikbuzz.Live.API
```

Use your own secrets. SQL Server connection already points to localhost\SQLEXPRESS, database KrikbuzzLive, with Windows integrated authentication. Migration and demo seed run automatically. See Backend/README.md for the full guide and Backend/docs/VERIFICATION.md for the real test results. The Windows SQL Server instance and live Gemini provider must still be checked on your machine.

API: http://localhost:5080/api/health
Swagger: https://localhost:7080/swagger
JWKS: http://localhost:5080/.well-known/jwks.json

## 2. Start the frontend

Open a new terminal from the extracted Krikbuzz.Live root:

```powershell
cd Frontend
npm ci
npm start
```

Open http://localhost:4200. The existing proxy.conf.json routes /api, /ws and /hubs to the backend port 5080. Do not run a mock server simultaneously with the real API. Node.js 24 recommended.

## 3. Verification

Backend: actual .NET build, 31 tests passed, and 50 native WebSocket clients passed against the actual Kestrel/SQLite backend both directly and through the Angular proxy. Frontend: Angular build, seven score/replay tests and Chromium smoke tests against the frontend contract fixture passed; real API compatibility through the proxy was checked separately. SQL Express, live Gemini, and two-instance Redis require your real environment. Optional Redis and summary backend support are included; the previous frontend has no dedicated summary panel.
