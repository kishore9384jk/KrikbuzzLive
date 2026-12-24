# V2 verification report — 22 Dec 2026

The following checks were executed against this **upgraded** backend, not the earlier archive:

| Verification | Result |
|---|---|
| NuGet restore with committed package lock files | Passed |
| Build all projects with .NET SDK 10.0.100 | Passed — 0 warnings, 0 errors |
| xUnit test suite | **43 passed, 0 failed** |
| EF Core SQL Server migration scaffolding | Passed — generated additive AdminMatchControlsAndWicketPush migration |
| EF Core no pending model changes | Passed |
| Generated idempotent full and upgrade SQL scripts | Passed |
| Real Kestrel native WebSocket probe with 50 clients | Passed — common seq #2–#4; 10.6 ms worst fan-out arrival spread; 80.5 ms worst server-created-to-receipt; all three missed seq #5–#7 replayed in order |
| Encrypted Web Push | Integration test passed — real VAPID/encryption/library and mock HTTPS recipient; ownership checks and unsubscribe |
| Groq and Gemini gateway | Mock HTTP 429 -> fallback test passed; gateway then avoids repeated request to cooled-down provider; quota reservation and batch selection validation passed |
| Admin match management, snapshot, empty-body admin simulator, next-over prediction check, chat history | Real API + SQLite integration tests passed |

The 43 tests use real ASP.NET Core, EF Core SQLite test databases, authentication/authorization, native WebSockets and SignalR; AI responses and push provider HTTP delivery are deterministic/mocked where required. Kestrel load test used SQLite, local network, one process, demo interval 2.5 seconds; it is not a public deployment or SQL Server Express load test. A failing LINQ projection in the first revision of chat history was fixed and the full suite was rerun.

## Remaining checks on your machine

1. Apply included migration to your backed-up SQL Server Express DB. The generated upgrade script only adds AutoSimulate and WicketSubscriptions, but actual migration against your database was not executed here.
2. Preserve signing key directory and Windows account; test login with existing users and JWT/JWKS.
3. Set real Groq/Gemini keys and available model IDs. Run tools/test-ai.ps1 and actual moderated chat. **No live AI credentials were supplied or used here.** Free-tier quotas do not guarantee one AI line per ball over 24 hours. Batches and cooldown prevent request storms, but capacity and token limits still matter. Verify a sustained workload and monitor pending commentary before claiming M6 fully satisfied.
4. Run the 50-client test against your SQL Express-backed local deployment and then public link. Verify under load, reconnect and persistence.
5. Configure real VAPID pair and implement Angular Push API subscription and service worker. Test notification delivery while browser is closed on supported platforms. Backend enabled only with opt-in, keys, and subscriptions; external push delivery not tested.
6. Implement Angular installable PWA with offline scorecard cache and browser microphone transcription. The backend snapshot + text Ask endpoints are ready; **PWA and voice are not end-to-end complete** until frontend phase.
7. Test G1 with shared SQL Server and Redis on two instances; no cross-instance test here. Gateway request budgets are process-local; use one background worker or divide budgets across replicas. G2 three-fact summary is implemented and test verified with fake AI; live model ordering requires configured provider.
8. Deploy publicly, TLS/WSS, and run evaluation contract. No public deployment or production load/SLA claimed.

## Architecture choices

- Existing Angular wire contract remains intact. Added fields and endpoints are backward-compatible. No current frontend files in this archive.
- Match control restricts future prediction to the next unstarted over. Native websocket ball seq remains authoritative.
- Leaderboard ranks now linear after sorting. For efficient live frontend refresh, react to over/innings boundaries from the ball stream; current old frontend polls.
- Commentary AI selects fact-bound lines in one validated batch; every delivery retains deterministic fallback immediately. No fake AI success flag. Async summary and push do not block score broadcasting.
- Push provider endpoint allowlist and disabled redirects reduce SSRF risk. Web push has at-least-once behavior on crash; frontend deduplicates using match/sequence tag. Per-subscription DB polling is suitable for demos, not 100,000 subscribers.
- Old v1 verification in V1-* docs is historical only.
