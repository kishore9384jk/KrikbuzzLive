# Krikbuzz Live — backend v2 (Angular dashboard-ready)

ASP.NET Core / .NET 10, Clean Architecture, SQL Server Express, EF Core, repository and application service layers, RS256 JWT Bearer and public JWKS, native WebSocket ball feed, SignalR chat, optional Redis relay, Groq/Gemini AI gateway, match management and browser Web Push support. This ZIP is **backend only**; the upgraded Angular frontend is a separate phase.

## 1. Upgrade the previous project without losing data

1. Back up your existing `KrikbuzzLive` database in SSMS; stop the old API. Keep the old source until the replacement works.
2. Extract this ZIP to a new directory. The default connection string still points to `localhost\SQLEXPRESS`, database `KrikbuzzLive`, Windows authentication. It is in `Krikbuzz.Live.API/appsettings.json`. If yours differs, set `ConnectionStrings:Default` in User Secrets. Do not drop the existing database.
3. **Preserve the old protected signing key storage** (usually `Krikbuzz.Live.API/keys`, but use the actual configured `KeyStorage:Path`). Copy it securely to the replacement path and run under the same Windows account with DPAPI; the SQL SigningKeys rows refer to private-key files. Never commit those keys. If an existing database is restored on another machine, configure a managed signing-key migration/rotation; do not silently discard keys.
4. Install .NET 10 SDK and start SQL Server Express. Open `Krikbuzz.Live.Backend.sln` in Visual Studio; select **Krikbuzz.Live.API** as startup. The prior UserSecretsId is unchanged, so local secrets (including old Gemini configuration and disabled background setting) can persist.
5. From the Backend folder:

```powershell
dotnet restore --locked-mode
dotnet build
dotnet test
```

The initial migration and the additive **AdminMatchControlsAndWicketPush** migration are included. The second adds `Matches.AutoSimulate` and `WicketSubscriptions`. No new Add-Migration is needed. Automatic initialization applies pending migrations when the API starts. Alternatively, run explicitly from the Backend folder after backing up:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --project Krikbuzz.Live.Infrastructure --startup-project Krikbuzz.Live.API
```

If dotnet-ef is already installed, skip the install. Visual Studio Package Manager Console equivalent: choose Infrastructure as default project and API as startup project, then `Update-Database`. Existing schema created outside EF migrations may need a manual reconciliation; **never use database deletion to bypass a migration error**. The generated idempotent SQL scripts are in `database/`.

## 2. Configure Groq (recommended for the next local test)

In the API project folder (not the solution folder):

```powershell
cd Krikbuzz.Live.API
dotnet user-secrets set "AI:Provider" "Groq"
dotnet user-secrets set "Groq:ApiKey" "YOUR_ACTUAL_GROQ_KEY"
dotnet user-secrets set "Groq:Model" "openai/gpt-oss-20b"
dotnet user-secrets set "Groq:TimeoutSeconds" "30"
dotnet user-secrets set "AI:BackgroundEnabled" "false"
dotnet user-secrets set "AI:FallbackProvider" ""
```

Create a key at https://console.groq.com/keys. Check your live organization's model list, rate limits and billing before choosing a model. Keys are never included. If you do not have an admin in the database, set `Admin:Email` and `Admin:Password` (strong password) before startup. Credentials are only used for initial creation; changing the secret does not change an existing user's password.

```powershell
dotnet run --launch-profile Krikbuzz.Live.API
```

API http://localhost:5080/api/health; Swagger https://localhost:7080/swagger (may need `dotnet dev-certs https --trust`); JWKS http://localhost:5080/.well-known/jwks.json. Test with a Fan JWT using Swagger or the existing Angular client. A safe chat returns **201**, abuse explicitly blocked by AI returns **422**, five attempts in ten seconds gives **429**, and provider failure gives **503** (fail closed).

Admin JWT: `GET /api/admin/ai-status` shows configured providers, local request counts, last status and cooldown (no keys, prompts or response bodies). Test chat before enabling background jobs.

A one-request provider probe (stop the backend or leave background AI disabled) from the Backend directory:
```powershell
.\tools\test-ai.ps1 -Provider Groq
```
Use `-Provider Gemini` to verify Gemini without exposing secrets.

After confirming moderation and available capacity:

```powershell
dotnet user-secrets set "AI:BackgroundEnabled" "true"
```

Restart. Query SSMS:

```sql
SELECT TOP 30 Seq, Commentary, AiCommentaryGenerated
FROM dbo.Balls
WHERE MatchId = 'demo'
ORDER BY Seq DESC;
```

Fallback text is immediate, and AI completion follows asynchronously, when quota is available. Existing pending balls are processed first; do not assume the newest row becomes AI-generated immediately.

## 3. Gemini or optional fallback

```powershell
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GEMINI_KEY"
dotnet user-secrets set "Gemini:Model" "gemini-helium"
dotnet user-secrets set "AI:FallbackProvider" "Gemini"
```

Set `AI:Provider` to `Gemini` to use it first (and `Groq` as fallback if desired). Empty fallback disables it. The provider gateway uses distinct request formats and parses JSON objects, with local shared rolling rate budgets, reserved slots for interactive requests, exponential cooldown on errors (including Retry-After), and optional fallback. It never retries on a tight loop. Provider status after an app restart is not persisted, and the gate is **per process**, not global across replicas. Start one background worker across replicas or divide available provider limits; the provider itself can impose lower token/rate limits. Configure actual provider limits rather than assuming sample values are guaranteed:

- `AI:GroqRequestsPerMinute`, `AI:GroqRequestsPerDay`, equivalent Gemini keys.
- `AI:ReserveInteractivePerMinute`, `AI:ReserveInteractivePerDay`.
- `AI:BatchSize` (1–64), `AI:FlushAfterSeconds`, `AI:BackgroundMinIntervalSeconds`.

The supplied limits are conservative examples based on a small testing tier, **not a capacity guarantee**. At 2.5 seconds per delivery, continuous demo generates ~34,560 balls/day. Even a full batch of 24 needs at least 1,440 commentary requests/day before summaries, chat and Ask. With small free tiers, pending jobs accumulate; never claim M6 is fully operational under an exhausted quota. Use sufficient paid capacity or another supported provider, improve batching and monitor the pending count. Constrained AI selects factual lines from permitted options; it is not unrestricted generative prose.

## 4. Architecture

- Domain: entities and pure score/prediction rules.
- Application: DTOs, interfaces, services, grounded Ask, fact-bound commentary and summaries, subscription validation.
- Infrastructure: EF Core SQL repositories, transaction locks, AI gateway, quota gate, simulator, batch work, Web Push delivery, key protection.
- API: controllers, authentication middleware, WebSocket, SignalR, Redis relay and DI.
- Tests: xUnit rule and API tests, mocked provider transport, WebSocket and chat tests.
- tools: 50+ client load probe and existing proxy probe.

No client-only enforcement of admin or moderation.

## 5. Endpoint contract

Public unless noted. All fields camelCase; enums are strings. Protected endpoints accept `Authorization: Bearer <token>`.

| Method | Route | Purpose |
|---|---|---|
| GET | /api/health | {status:"ok"} |
| GET | /.well-known/jwks.json | RSA public keys |
| POST | /api/auth/signup, /api/auth/login | JWT, user, refresh token |
| POST | /api/auth/refresh, /api/auth/logout | refresh rotation/revocation |
| GET | /api/auth/me | authenticated user |
| GET | /api/teams | teams and players |
| POST | /api/teams | Admin create team: name, shortName, country, players (11 names in batting order) |
| GET | /api/matches | all match metadata, autoSimulate |
| GET | /api/matches/{id} | scorecard |
| POST | /api/matches | Admin match creation: name, teamAId, teamBId, oversPerInnings, startTime (UTC ISO), autoSimulate |
| PUT | /api/matches/{id} | Admin update name/start time/status within safe transitions |
| POST | /api/matches/{id}/control | Admin {action:"start"\|"resume"\|"pause"} |
| POST | /api/matches/{id}/simulate | Admin optional {count:1–30}; empty body defaults to 1 |
| POST | /api/matches/{id}/balls | Admin manual validated delivery |
| GET | /api/matches/{id}/balls?since=0 | {balls:[...]} all after cursor |
| WS | /ws?matchId=demo&since=0 | native JSON ball frames with increasing seq, commentary updates |
| POST | /api/matches/{id}/predictions | Fan {innings,over,bucket}; next unstarted over only |
| GET | /api/matches/{id}/leaderboard | total and rank |
| POST | /api/matches/{id}/chat | Authenticated {text}, moderated |
| GET | /api/matches/{id}/chat?since=0&take=50 | Authenticated moderated history, optional cursor; without since latest page ascending |
| Hub | /hubs/chat | authenticated JoinMatch, event chat |
| Hub | /hubs/match | public match stream/group |
| POST | /api/matches/{id}/ask | {question} -> {answer}; voice transcripts use same endpoint |
| GET | /api/matches/{id}/innings/{innings}/summary | three stored highlights, aiGenerated |
| GET | /api/matches/{id}/snapshot | consistent offline cache DTO: matchId, lastSeq, savedAt, scoreboard |
| GET | /api/admin/overview | Admin counts for dashboard |
| GET | /api/admin/ai-status | Admin, sanitized provider diagnostics |
| POST | /api/admin/users/{id}/role | Admin role change |
| GET | /api/push/config | public enabled + VAPID public key |
| POST | /api/push/matches/{id} | authenticated subscribe, {endpoint,keys:{p256dh,auth}} |
| GET | /api/push/subscriptions | authenticated own subscriptions (no endpoint or keys returned) |
| DELETE | /api/push/subscriptions/{id} | authenticated unsubscribe own subscription |

**Matchmaking:** teams must be different. A scheduled match with autoSimulate true begins when its UTC start time is due. Start enables manual deliveries; resume starts/continues automatic balls; pause stops automatic delivery but leaves match live for manual scoring. The always-live `demo` cannot be paused by Admin and loops indefinitely; non-demo matches complete after two innings. The simulator defaults to 2.5s and never awaits Gemini or push. Multiple automatic matches can increase processing load, so load-test target deployment.

## 6. Web Push wicket notifications (backend)

Requires secure browser origin (HTTPS or localhost), user opt-in, service worker, and VAPID pair. Generate the pair once in the API project:

```powershell
dotnet run -- --generate-vapid-keys
dotnet user-secrets set "Push:Subject" "mailto:YOUR_CONTACT_EMAIL"
dotnet user-secrets set "Push:PublicKey" "GENERATED_PUBLIC_KEY"
dotnet user-secrets set "Push:PrivateKey" "GENERATED_PRIVATE_KEY"
dotnet user-secrets set "Push:Enabled" "true"
```

Keep the private key out of screenshots/Git/Angular; keep stable across deployments and replicas. The push service polls durable per-subscription cursors for newly committed wicket deliveries and sends encrypted Web Push messages with VAPID. It uses independent background work with an atomic claim lease, bounded concurrent sends, retry after lease expiry, and removes 404/410 subscriptions. Old wickets (>5 minutes) are skipped; duplicate delivery is possible on crash, and the notification tag identifies match/seq for browser dedup. Only known public push service endpoints are accepted; redirects are disabled. Endpoints and keys should be treated as private data. At large scale replace per-subscription DB polling with partitioned fan-out workers/outbox and capacity limits. No public service is contacted unless Push is enabled and subscriptions are created.

The live Angular redesign still needs to register a service worker, request permission, subscribe using the public key, call the subscription API, handle notification clicks and unsubscribe. The browser receives JSON including `notification: {title,body,tag,data:{url,matchId,seq}}`. For PWA, cache **only public scorecard snapshots** (not tokens, private chat or admin responses), show stale timestamp and recover balls from lastSeq when online. Voice Ask is the browser microphone-to-text workflow calling the existing grounded Ask endpoint. These frontend-dependent features are **not yet complete end-to-end in this backend-only ZIP**.

## 7. Run tests and deployment

```powershell
dotnet test
# with a real running backend in another terminal, from Backend:
dotnet run --project tools/Krikbuzz.Live.LoadTest -- http://localhost:5080 50
```

Use SQL Server Express and the real API to repeat verification. Load probe is read-only; it checks 50 actual sockets, three common deliveries within 1 second and three missed-ball replays. Existing frontend Angular dev proxy routes /api, /ws and /hubs to http://localhost:5080. Public deployment must use HTTPS/WSS, a long-running backend, SQL Server/Azure SQL, production reverse proxy with WebSocket upgrades, persistent protected signing keys, correct origins and deployment secrets. Do not use localhost SQL Express from a cloud server. Enable Redis by setting `Redis:ConnectionString` on two instances with the same database, signing key storage and certificate; test cross-instance replay. Linux production requires the configured Data Protection X.509 certificate; Windows developer DPAPI key storage is tied to the Windows account.

Existing initial migration is retained. See `docs/VERIFICATION.md` for current executed evidence and remaining checks.
