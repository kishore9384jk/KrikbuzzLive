# Frontend V2 verification

Development verification ran locally on the prepared Angular 22 project and the actual ASP.NET Core Backend V2, using an isolated temporary SQLite database (not the user's SQL Server database). All database writes were test data. Browser tests ran in Chromium at desktop and mobile viewports.

## Executed checks

| Check | Observed result |
|---|---|
| Production Angular build (final source, 2026-12-23) | PASS, initial raw bundle 327.43 kB, initial estimated transfer 87.59 kB, no Angular compilation errors |
| Content-versioned app shell generator | PASS, 13 precached assets |
| Score reducer unit tests (final source) | 8/8 PASS: legal-ball overs, extras, wicket accounting, sequence gap detection, duplicate suppression, replay, prediction rules, snapshot seeding |
| HTTP and native WS via Angular dev proxy | PASS, separate fixture |
| Signup, Bearer auth, prediction/leaderboard, duplicate rejection | PASS, fixture AND real Backend V2 API checks |
| SignalR chat | PASS, fixture accepted message, dedup and HTTP 422 rendering; real Backend V2 authenticated hub and missing-provider fail-closed state |
| Real V2 REST contract via preview reverse proxy | PASS: admin authorization, team creation, match creation, control, manual balls, scorecard, prediction settlement, summary, chat history, Ask and push configuration |
| 50 actual WebSocket clients through preview reverse proxy to real Backend V2 | PASS (previous run): 3 common deliveries, maximum observed createdAt-to-arrival 123 ms, maximum arrival spread 11 ms, 3 missed deliveries replayed in order |
| Real browser, final source | PASS: live score, scorecard, Ask, dark theme, service worker offline reload and ordered catch-up |
| Real browser, final source | PASS: signup, JWT prediction, authenticated chat, honest missing-AI and disabled-Push states |
| Real browser, final source | PASS: admin login, dashboard, new 11-player team, schedule/start, manual ball entry, simulate/pause/resume, AI diagnostics |
| Real browser, final source | PASS: 390px mobile layout, no uncaught page errors |

## Scope and remaining acceptance checks

- The load results are local observations with SQLite and a synchronized clock, not a guarantee against live SQL Server, production networks or 100,000 fans. Run the included read-only load probe on the actual public deployment and SQL Server.
- The real Groq/Gemini key, quotas, successful AI commentary and real AI abuse rejection need to be validated using the user's provider configuration. Mocked 422 and accepted chat are not live AI proof.
- Push registration/deregistration, notification payload parsing and service worker notification click are implemented; disabled-server state is verified. Live encrypted notification delivery requires the Backend V2 VAPID pair, a supported browser and notification permission. It was not tested with a real external push service.
- Voice input uses browser speech recognition where available; real microphone recognition was not exercised by the headless test. Typed Ask is tested.
- Installable PWA manifest and app-shell cache are built; offline page reload/recovery was verified. Device-specific install prompts and notifications depend on browser support.
- Admin role editing requires a known user GUID because Backend V2 exposes role change but not all-users listing. Existing JWT role claims are refreshed per backend token policy.
- The backend owns match simulation, locks, predictions, AI guardrails, persistent SQL data, roles and optional Redis coordination. Frontend includes no SQL credential or Groq key.
- Redis cross-instance test and public deployment were not performed.
