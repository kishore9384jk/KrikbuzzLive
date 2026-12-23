# Evaluation and verification — 22 Dec 2026

## Actual executed checks

| Check | Evidence |
|---|---|
| Restore and build using actual .NET SDK 10.0.100 and NuGet dependencies | Passed; zero warnings, zero errors after updating the flagged transitive cryptography dependency |
| xUnit real API + rule tests | **31/31 passed** (real ASP.NET middleware, EF SQLite database, deterministic test AI) |
| Independent RS256 JWKS token verification | Passed: JWKS public modulus/exponent verified signed JWT, modified signature rejected |
| Sequence / REST cursor / WebSocket replay | Passed, including overlapping replay and writes |
| Prediction lock/deduplicate/settle | Passed real repository transaction and scoring tests |
| Chat rate limit and 422 moderation | Passed with deterministic test AI |
| SignalR chat WebSocket push to two authenticated clients | Passed against actual ASP.NET TestServer |
| Nonblocking durable AI commentary and innings summary | Passed with deterministic test provider; invalid free-form/out-of-range commentary rejected |
| Actual Kestrel + SQLite native WebSocket load test | **50 concurrent clients**; three common live deliveries; worst arrival spread 1.8 ms; worst server createdAt-to-arrival 16.9 ms; reconnect replay of three missed deliveries passed |
| Actual Kestrel + SQLite through existing Angular proxy | **50 concurrent clients**; three common live deliveries; worst arrival spread 1.5 ms; worst server createdAt-to-arrival 21.9 ms; three missed deliveries replayed in order |
| Actual Angular proxy HTTP smoke | Passed actual health, Fan signup/Bearer prediction, leaderboard, Ask fallback, 403 on Fan simulate, 503 on unconfigured moderation, Admin login/simulation. |
| EF SQL Server migration generation | Generated migration, model snapshot, idempotent SQL script; EF reported no pending model changes. No actual SQL Server instance used. |

Latency numbers are local, short-duration samples on a single process and SQLite. They validate the real native WebSocket application path in this environment, **not** latency on localhost\SQLEXPRESS, a cloud deployment, Redis, or 100,000 fans.

The 31 tests exercise actual compiled API code, not an HTTP mock. The AI provider alone is faked in test runs so that moderation tests and durable work verification are deterministic. The earlier Angular client's browser smoke test used a contract fixture; the new actual API is wire-compatible and was separately exercised through Angular's actual development proxy.

## Checklist

| Requirement | Status | Where implemented / caveat |
|---|---|---|
| M1 Auth and roles | Implemented, tests pass | JWT bearer RS256, JWKS, signup/login, role guards, hash, refresh rotation. Windows DPAPI not directly tested in Linux development. |
| M2 Stored sequenced ball / accurate score | Implemented, tests pass | EF repos, pure domain scoring, atomic write lock, simulator. SQL Express actual integration remains to be run. |
| M3 Realtime and ordered replay | Implemented, 50-client local tests pass | One shared per-match tail with stored replay then live tail, bounded subscriber queues. Real SQL-server latency must be measured separately. |
| M4 Predictions | Implemented, tests pass | One per Fan/over, lock on first delivery (including extras), 10/3/0 settlement, leaderboard. Existing frontend polls every 2.5s. |
| M5 Chat | Implemented, tests pass with fake AI | SignalR push, durable accepted messages, database sliding window, 422/429/503. Actual Gemini moderation still requires valid configuration and adversarial tests. |
| M6 AI | Implemented, provider-dependent | Persisted pending ball jobs + constrained AI caption, deterministic Ask facts + intent classification. Actual Gemini calls/quotas not tested. Pending jobs retry when provider available; fallback available immediately. |
| M7 Product quality | Existing Angular frontend is compatible | API errors and 401/403/422/429/503 handled by client. The earlier responsive UI exists in the separate Angular ZIP. |
| G1 Redis across two instances | Optional implementation, unverified | SignalR Redis backplane + cross-instance hints, shared SQL cursor/rate limits. Test using shared SQL Server and Redis on two instances. |
| G2 AI innings summary | Backend endpoint implemented and fake-AI integration test passes | Three persisted grounded facts; model orders them; previous frontend does not display summary panel. |
| Bonus | Not implemented | Push notifications, offline PWA, voice Ask not part of this backend delivery. |

## Run the real environment verification

1. Start SQL Server Express, configure actual secrets and launch API. Confirm database KrikbuzzLive and migration history in SSMS.
2. Run xUnit tests, then run the read-only live probe against SQL Server: dotnet run --project tools/Krikbuzz.Live.LoadTest -- http://localhost:5080 50
3. Launch Angular, sign up, predict next over, verify roles, chat with two fans and ask supported/unsupported questions. With Gemini unconfigured chat must fail closed (503). Configure a real Gemini model and test both safe and abusive chat, commentary eventual completion and summary. No actual model key is included.
4. To test G1 run two API instances using one SQL Server, one Redis and shared signing key storage/certificate. Then connect fans to both URLs and verify chat delivery, SQL sequence continuity and reconnect between instances. Do not call optional good-to-have features production-proven until these steps pass.

## Additional assumptions and deliberate tradeoffs

- SQL database is named KrikbuzzLive, instead of reusing the previous EnsureCreated schema. Never drop or overwrite an existing team database for this archive.
- Code-first migration is generated and checked, but no Windows SQL Server was accessible. SQLite tests are real relational persistence and still do not prove SQL Server locking/connection credentials.
- Auth response retains refreshToken/expiresAt to remain compatible with previously delivered Angular frontend. The frontend signs in per app session; token storage remains in memory. Backend uses JWT Bearer, not a session-cookie mechanism.
- Continuous simulation is designed for around 2-second balls; runtime outages, provider/DB errors, machine load may violate the 3-second target. No availability SLA claimed.
- Text choices for AI commentary/summary are constrained because a free-form model can hallucinate. AI unavailable means fallback text and uncompleted durable AI jobs, not fake success.
- No deployment or Git commit history included; source, project references, migration, package locks, tests and documentation are in the ZIP.
