# Krikbuzz Live — Clean Architecture backend

ASP.NET Core **.NET 10**, EF Core / SQL Server Express, Repository Pattern, application service layer, JWT Bearer authentication with RSA/JWKS, native WebSocket + SignalR, continuous demo simulator, persistent predictions/chat and Gemini AI integration.

This is the **replacement backend** for the Angular client delivered separately. Its existing proxy targets and DTO contract are unchanged. Do not start the old backend and this one on the same port.

## Quick start — Windows, Visual Studio / SQL Server Express

1. Install .NET 10 SDK and SQL Server Express. Start SQL Server (`SQLEXPRESS`) in Windows Services, and ensure your Windows account can authenticate and create the database. In Visual Studio, open `Krikbuzz.Live.Backend.sln` and select **Krikbuzz.Live.API** as startup project.
2. The default connection is already configured in `Krikbuzz.Live.API/appsettings.json`. The doubled backslash is JSON escaping, not a different server name:

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost\\SQLEXPRESS;Database=KrikbuzzLive;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;MultipleActiveResultSets=False"
  }
}
```

The database name **KrikbuzzLive** was chosen to keep the clean schema separate from the earlier backend. Never point this new migration at an existing incompatible database. The local development connection trusts the development SQL certificate; for non-local/production SQL Server, configure valid TLS certificates and set TrustServerCertificate=False.

3. Configure secrets. In PowerShell, from the solution root:

```powershell
cd Krikbuzz.Live.API
dotnet user-secrets set "Admin:Email" "your-admin@example.com"
dotnet user-secrets set "Admin:Password" "<your strong 10+ character password>"
dotnet user-secrets set "Gemini:ApiKey" "<your actual Gemini API key>"
dotnet user-secrets set "Gemini:Model" "<a Gemini model ID available to your API key>"
dotnet dev-certs https --trust
dotnet run --launch-profile Krikbuzz.Live.API
```

Do not literally use the placeholder passwords or keys. Passwords need upper/lowercase letters, a digit, and a symbol; signup always creates a **Fan**. The configured admin is seeded on first startup if the email does not exist. An existing fan email is deliberately NOT elevated automatically. There is no hardcoded administrator password or Gemini credential. If a configured model is unavailable, Ask uses narrow deterministic facts; background AI work stays pending; chat fails closed with HTTP 503.

4. The generated SQL Server migration `InitialCreate` is included. By default the app automatically creates/migrates the schema and seeds the fictional Coastal Comets vs Summit Falcons match `demo`. The match begins automatically every ~2 seconds. You do not need to manually create all the tables in SSMS. For manual schema setup, run `database/InitialCreate.sql` against a **new selected database** (e.g., create and select KrikbuzzLive first); application startup still seeds the demo, signing key and optional admin. The idempotent script and migration were generated/checked with EF Core; executing them against actual SQL Server Express still requires your Windows instance.

5. Start the separate Angular project using `npm ci` and `npm start`. Its existing `proxy.conf.json` sends `/api/**`, `/ws` and `/hubs/**` to the unchanged backend HTTP port **5080**. Frontend at http://localhost:4200. API health at http://localhost:5080/api/health. Development Swagger at https://localhost:7080/swagger. Sign in via the Angular UI or use Swagger **Authorize** with the access token only.

## Build and verification

From the solution root:

```powershell
dotnet restore --locked-mode
dotnet build --no-restore
dotnet test --no-build --no-restore
dotnet run --project tools/Krikbuzz.Live.LoadTest -- http://localhost:5080 50
```

The load probe requires a running API and demo simulator. It opens genuine native WebSocket connections, checks sequence/order, samples three common balls across all clients, measures delays, then disconnects/reconnects one client and checks replay. Use synchronized clocks and a dedicated test environment, not a production service without authorization.

**Verification from development environment:** actual .NET build passed with zero warnings/errors; 31 xUnit unit/integration tests passed against a real application pipeline with isolated SQLite files and deterministic test AI. 50 real WebSocket clients also passed against actual Kestrel/SQLite and through the Angular proxy. The supplied SQL Express connection and EF migration are ready, but the Windows SQL Server Express instance and live Gemini credentials were not available here. See `docs/VERIFICATION.md`.

### Explicit SQLite development mode (optional)

SQL Server is the default. SQLite is only an opt-in Development/test option so a machine without SQL Express can exercise the real API. Never use this setting for a production deployment.

```powershell
cd Krikbuzz.Live.API
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Database__Provider = "Sqlite"
$env:ConnectionStrings__Default = "Data Source=krikbuzz-dev.db"
dotnet run --launch-profile Krikbuzz.Live.API
```

Use a different key-storage directory if switching databases. To return to SQL Express stop the server and remove those process-local environment variables: `Remove-Item Env:Database__Provider,Env:ConnectionStrings__Default`. Do not mix signing key files or credentials between databases.

## Solution structure — actual separate projects

```
Krikbuzz.Live.Backend.sln
├── Krikbuzz.Live.Domain
│   ├── Models/                    # User, Match, Ball, Team, Innings, Prediction, Chat, keys
│   └── Rules/                     # Pure cricket scoring and prediction rules
├── Krikbuzz.Live.Application
│   ├── DTOs/                      # Request / response contracts, validation
│   ├── Interfaces/
│   │   └── Repositories/          # Persistence ports (no EF dependency)
│   ├── Services/                  # Auth, Match, Ball, Prediction, Chat, Ask, AI summaries
│   ├── Helpers/                   # Application exceptions and supporting rules
│   ├── Configurations/            # Options
│   └── Validators/
├── Krikbuzz.Live.Infrastructure
│   ├── Data/                      # AppDbContext, migration, initialization, SQL locks
│   ├── Configurations/            # EF entity mapping, indexes, relationships
│   ├── Repositories/              # SQL/EF implementations of application ports
│   ├── Security/                  # RS256 key manager, JWT issuer, PBKDF2 password hash
│   ├── Realtime/                  # Shared ordered ball stream
│   ├── AI/                        # Gemini HTTP adapter
│   └── BackgroundServices/        # Simulator, durable AI worker and key rotation
├── Krikbuzz.Live.API
│   ├── Controllers/               # Auth, matches, engagement, health, JWKS
│   ├── Hubs/                      # Raw WebSocket, SignalR
│   ├── Realtime/                  # Redis bridge and transport publication
│   ├── Middleware/                # ProblemDetails, security headers
│   ├── Security/                  # JWT claims helper
│   └── Program.cs                 # Dependency injection / middleware composition
├── Krikbuzz.Live.Tests            # Unit + real API/SQLite/SignalR integration
├── tools/Krikbuzz.Live.LoadTest    # Real live WebSocket load/reconnect probe
└── database/InitialCreate.sql      # Generated SQL Server EF migration script
```

Dependency direction: **Domain has no external project dependencies; Application depends on Domain; Infrastructure implements Application ports; API composes Application and Infrastructure.** Services do not import EF Core/DbContext or ASP.NET Identity, and controllers do not access repositories directly. DTOs are not database entities. The repository implementation is injected via its interface.

```mermaid
flowchart LR
    A[Angular proxy] --> B[API Controllers / Hubs]
    B --> C[Application Services]
    C --> D[Repository Interfaces]
    C --> E[Domain models and rules]
    F[Infrastructure Repositories] -. implements .-> D
    F --> G[EF Core DbContext]
    G --> H[(SQL Server Express)]
    B --> I[Transport adapters]
    I --> J[WebSocket and SignalR]
    C --> K[AI and token ports]
    L[Gemini / RSA adapters] -. implements .-> K
```

## HTTP / WebSocket contract

All JSON uses camelCase; enum strings match the Angular models. Protected routes use `Authorization: Bearer <access token>`.

| Method | Route | Access / body |
|---|---|---|
| GET | /api/health | Open, status ok |
| GET | /.well-known/jwks.json | Open public verification keys, no private key material |
| POST | /api/auth/signup | {email,password,name}; returns token, user, refreshToken, expiresAt |
| POST | /api/auth/login | {email,password}; same auth response |
| POST | /api/auth/refresh | {refreshToken}; rotates token |
| POST | /api/auth/logout | {refreshToken}; revokes refresh token |
| GET | /api/auth/me | Authenticated |
| GET | /api/matches | Open |
| GET | /api/matches/{id} | Scoreboard (match + current innings pair) |
| GET | /api/matches/{id}/balls?since=0 | {balls:[...]} ordered by seq |
| WS | /ws?matchId=demo&since=0 | Open; ball and commentary messages |
| POST | /api/matches/{id}/predictions | Fan; {innings,over,bucket} |
| GET | /api/matches/{id}/leaderboard | Open |
| POST | /api/matches/{id}/chat | Authenticated; {text} |
| Hub | /hubs/chat | Authenticated SignalR; invoke JoinMatch(matchId), event chat |
| Hub | /hubs/match | Open SignalR group and StreamBalls(matchId,since) |
| POST | /api/matches/{id}/ask | Open; {question}, {answer} |
| POST | /api/matches/{id}/simulate | Admin; {count:1..30} |
| GET | /api/matches/{id}/innings/{innings}/summary | Open; {innings,highlights:[3],aiGenerated} |
| GET/POST | /api/teams | Open GET / Admin POST |
| POST/PUT | /api/matches or /api/matches/{id} | Admin match create/update |
| POST | /api/matches/{id}/balls | Admin manual delivery (validated) |
| POST | /api/admin/users/{id}/role | Admin; {role:"Fan" or "Admin"} |

Example native frame:
```json
{"type":"ball","seq":42,"matchId":"demo","innings":1,"over":6,"ball":3,"runs":4,"extras":0,"extraType":"None","isLegalDelivery":true,"wicket":false,"wicketType":null,"batsmanId":1,"bowlerId":15,"dismissedPlayerId":null,"commentary":"FOUR! Finds the boundary.","createdAt":"2026-12-22T10:00:00Z"}
```
Delayed AI update: `{"type":"commentary","matchId":"demo","ballSeq":42,"commentary":"Over 6, delivery 3: FOUR! Four runs off the bat."}`. Ball seq stays the same. Commentary never increments score.

### Authentication and JWKS

- PasswordHash is generated with ASP.NET Core Identity's password hasher (salted PBKDF2). Database never contains raw passwords.
- Access JWT is RS256 (asymmetric RSA-3072); contains sub, name, role, jti, iss, aud and exp. The header contains kid. API validates issuer, audience, lifetime, algorithm and signature against the same in-process public key set as JWKS.
- JWKS controller publishes kty, use, alg, kid, n and e only. Private signing keys are Data Protection ciphertext on disk; the database stores public key and a protected-file reference. No per-user JWT bearer access tokens are persisted on the server. Rotating refresh tokens have cryptographically random values, SHA-256 hashes in SQL and replay detection.
- Windows uses DPAPI by default for Data Protection keys unless you configure a certificate. Linux Development logs an unencrypted key-ring warning without a certificate; production Linux requires a certificate. In production configure a secure shared persistent key volume and certificate, TLS, protected DB credentials, trusted proxy headers and proper allowed origins. All replicas must share database and signing keys/certificate. Secure key directory is not included in the ZIP.
- Already-issued access tokens continue to work until expiry (15 minutes, with 30-second allowed clock skew) after logout/role change. Do not interpret refresh-token revocation as immediate access-token revocation.

### Realtime correctness and scale

Each delivery and its seq are persisted within a per-match SQL transaction protected by sp_getapplock and a unique (MatchId, Seq) index. Over scoring and innings state/summary are committed atomically. The SQL table is authoritative. The shared tailer subscribes before replay, replays ordered rows and then drains the queued live tail, skipping duplicate seq values. A bounded subscriber queue disconnects slow clients; the next connection uses since=last confirmed seq. Per-active-match tailer, not per-client DB polling. The database has indexes for seq, innings, prediction uniqueness, and AI pending work.

Optional Redis backplane:
```powershell
dotnet user-secrets set "Redis:ConnectionString" "localhost:6379"
```
Configure on each instance along with the **same** SQL Server database, shared signing key storage/certificate, and distinct server port. SignalR uses Redis for cross-instance hub delivery. Raw sockets use Redis ball-wake and commentary hints; 250ms SQL polling repairs missing wakeups. Server-side chat sliding-window attempts use SQL, so the limit is shared across instances. Start one instance first to apply migrations. The Redis two-instance deployment has not been exercised here. Persisted balls are replayable, but fan chat and commentary publications are best-effort; there is no historical chat GET API in this contract.

At 100,000 fans, the initial unbounded history response and connection establishment, outbound networking, memory/file descriptors and frontend leaderboard polling become major bottlenecks. Add paginated/watermarked score snapshots, a CDN/cache/push leaderboard, partitioned match streams, bounded queues/load shedding and measured horizontal scaling. Local 50-client measurements are not production capacity claims.

### AI ground truth, nonblocking work

- A ball is committed with a rule-based fallback immediately; the pending AI job is the ball row itself. A DB lease claims it, bounded concurrent workers use Gemini to select a fact-only permitted commentary line, then publish the update. Invalid/missing AI output stays pending and retries after lease expiry; no in-memory queue drops jobs on a restart. This intentionally prefers constrained AI text selection to unsafe free-form storytelling.
- Ask uses the model to classify intent only. Final numerical/name statements are formatted deterministically from stored scorecards; never display untrusted model-rephrased facts. Unsupported/unknown requests refuse or use a narrow supported keyword fallback. Model interpretation can still misunderstand a user's phrasing; tests enforce known refusal cases and no model-provided numerical answers.
- Moderation asks the model for a strict boolean verdict; explicit abusive verdict -> 422; anything unavailable/malformed -> 503; the 5 attempts/10 seconds SQL window counts rejected attempts too -> 429. Accepted rows persist before broadcasting.
- G2: an innings ends with exactly three deterministic facts persisted; AI can select their importance order in the background. The endpoint exposes whether that step completed. The earlier Angular client does not yet have a dedicated summary panel.
- Gemini API key and available model ID must be set to enable actual LLM calls. No external service availability, moderation quality, or every-ball AI completion SLA is asserted.

See docs/VERIFICATION.md for what was actually exercised and what remains to test.
