# Krikbuzz Live · Angular client

Standalone Angular 22 application using strict TypeScript, Signals, RxJS HTTP, official Microsoft SignalR JS client, and native WebSocket for sequenced balls. No demo data or AI/API credentials in the production frontend.

## Run with real backend

```
npm ci
npm start
```

Open http://localhost:4200, backend must listen on http://localhost:5080 in Development. Edit `proxy.conf.json` if its port changes. The app uses relative URLs; both /ws and /hubs proxy WebSocket upgrades. See the root START-HERE guide for SQL Server and Gemini setup.

```
npm test
npm run build
```

The production build is under `dist/krikbuzz-live/browser`. In production, serve this directory with an SPA fallback to index.html, configure the **hosting reverse proxy** to route /api, /ws, /hubs to ASP.NET Core, support WS upgrades, and use TLS. Angular CLI's dev proxy is not included in the production server.

## File layout

```
src/app/
  models/
    api.models.ts           # Exact backend camelCase DTO shapes and roles
    score.models.ts         # Pure, tested cricket score reducer
  services/
    auth.service.ts         # In-memory JWT/refresh, interceptor & admin guard
    matches.service.ts      # Typed HTTP API methods for match and engagement
    live.service.ts         # Native WS, history, replay cursor and commentary
    chat.service.ts         # Authenticated SignalR connection & rejoin
    socket-url.ts           # Same-origin ws/wss URL
    errors.ts               # API problem+json and network error display
  pages/
    matches/                # Match list
    match/                  # Score, commentary, scorecard, predictions, leaderboard, chat, Ask
    auth/                   # Login and signup
    admin/                  # Protected delivery simulator
  app.routes.ts
  app.component.ts
src/styles.css              # Responsive original UI
proxy.conf.json
tests/
  score.test.mjs
  mock-api.mjs              # test fixture ONLY
  proxy-contract.mjs
  browser_smoke.py
  live-contract.mjs         # against actual backend
```

## Frontend fixture test only

If ASP.NET/SQL Server is unavailable, use two terminals. Stop the real backend first because both would use port 5080.

```bash
# terminal 1
npm run mock:api
# terminal 2
npm start
```

The mock API is a synthetic, in-memory contract fixture. **Do not deploy it**, nor use it to claim backend security, AI quality, persistence, production latency or simulator correctness. It uses fictional team names matching the provided seed data. Test logins: register any unused synthetic email or use admin@example.test / AdminPass1! (fixture only, not a real backend admin account). Chat input BLOCK_TEST returns a simulated 422; moderation isn't AI in the fixture.

With both terminals running:

```bash
npm run test:proxy
```

For the browser suite install Python Playwright and Chromium (or set CHROMIUM_PATH to a compatible Chromium executable); execute `python tests/browser_smoke.py`. It captures test screenshots under /tmp and checks mobile overflow. The Linux helper `bash tests/run-fixture-smoke.sh` starts the fixture and Angular and runs the proxy test. The helper is optional; Windows users can use the two-terminal instructions.

## Read-only, actual backend load/reconnect test

Start the real backend simulator, then run:

```bash
npm run test:live
```

Default API_URL is http://localhost:5080; set API_URL if deployed. Default CLIENTS is 50. The script connects multiple real native WebSockets, checks contiguous seq and three deliveries seen by all after sockets open, measures spread and server-created-to-received latency (synchronized clocks required), then disconnects one client and verifies replay. This was provided for the real environment; it was **not** executed against the actual backend here. CLI fixture checks and the browser smoke test were executed.

## API behavior

- Public: guest live match, scorecard, leaderboard and Ask.
- Fan: registration/login, one next-unstarted-over prediction, live authenticated fan chat.
- Admin: login and protected simulate action. No signup can promote itself to admin; backend is authoritative.
- Auth state stays in memory only. Browser reload signs the frontend out. Refresh is serialized; sign-out revokes the active refresh token when possible. Existing access tokens remain valid until server expiry.
- The REST ball history is authoritative, then one WebSocket resumes from the last seq. Full reload rehydrates from persisted balls; UI shows a loading state. Live updates never depend on AI.
- Chat displays messages for the current session because the backend has no history endpoint. AI moderation may return 503 without a valid Gemini configuration.
- Leaderboard polling interval is 2.5 seconds, since there is no server leaderboard push event.
