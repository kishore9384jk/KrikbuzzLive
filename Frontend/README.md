# Krikbuzz Live — Angular Frontend V2

A mobile-first Angular match centre connected to **Krikbuzz.Live.Backend.V2** (ASP.NET Core .NET 10). This folder contains the frontend only. It does not connect directly to SQL Server, and it contains no LLM credentials.

## 1. Start the existing Backend V2 first

Use the separate Backend V2 project and its README to configure SQL Server Express, admin credentials and Groq. Run the backend from its API project or Visual Studio. It must respond at:

- http://localhost:5080/api/health (expected `{"status":"ok"}`)
- Native scoreboard WebSocket: `ws://localhost:5080/ws?matchId=demo&since=0`
- SignalR chat: `/hubs/chat`

The V2 backend contains the migrations. **There are no frontend migrations.** Do not delete your existing database or create another initial migration.

## 2. Start Angular (development)

Install Node.js 24 LTS (or the Node 22 version permitted by package.json). Open a separate PowerShell terminal in this extracted Frontend folder:

```powershell
node -v
npm ci
npm start
```

Open **http://localhost:4200**. Angular's dev server automatically uses `proxy.conf.json` to forward `/api/**`, `/ws` and `/hubs/**` to http://localhost:5080. If your backend uses another port, update all three targets in `proxy.conf.json`. Keep `ws: true` for WebSocket paths.

For daily development, use `npm start`. **Do not run npm start and npm run preview on port 4200 simultaneously.** No separate Angular CLI installation is necessary.

### Fan screen

- Browse and filter live, scheduled and completed matches.
- Track runs, wickets, legal-ball overs, run rate, current-over chips and sequence.
- Commentary: all deliveries or boundaries/wickets filter. AI commentary updates asynchronously.
- Scorecard: batting/bowling statistics. Predictions: choose and lock before the over; the server decides validity and scoring. Leaderboard refreshes periodically.
- Sign up as a **Fan** to participate in chat/predictions and subscribe to wicket alerts.
- Ask: type a question or use the voice input control on a supported browser.
- Highlights: choose a completed innings and load its three stored highlights; non-AI summaries are labelled.
- Light/dark theme is persisted on your browser.

### Admin dashboard

Use the admin email/password configured on the **backend**. Sign-in with the Admin role automatically opens `/admin`; the frontend route guard is a UI convenience, while the backend enforces authorization.

1. Open **Teams & squads → Register a team**. Provide team name, short code, country/region and exactly 11 names in batting order (players 7–11 bowl in auto simulations).
2. Open **Matches → Create a match**. Pick two distinct squads, overs (1–50), start date/time, and automatic or manual simulation. The date/time is entered in your local timezone and sent as UTC.
3. Select **Manage** on the match. Start it, pause/resume automatic deliveries, edit permitted details, simulate 1–30 deliveries, or manually score balls on a live paused match. Backend validates bowler changes, wickets and all cricket rules. The always-live demo cannot be paused.
4. **AI & access** shows sanitized provider configuration, quota/cooldown counters and last response status. An authorized admin can change a known user's role by GUID (no user list endpoint is provided by Backend V2). It does not display API keys.

## 3. PWA, offline scorecard, voice and wicket alerts

Use the **production build** to test service worker features. Stop the development server first (Ctrl+C), leave the backend running, then:

```powershell
npm run build
npm run preview
```

Open http://localhost:4200. This Node preview server serves the built SPA and proxies HTTP and WS to the V2 backend. Its default backend is port 5080; override with `$env:BACKEND_URL = "http://localhost:YOUR_PORT"` if needed. It is a local preview, not an internet-facing production server.

- The build generates a content-versioned service worker and precaches the Angular app shell, including lazy-loaded pages.
- Visit a match once while online. In DevTools, toggle offline then reload the match: its previously confirmed public scorecard appears with a stale timestamp. When online returns, the client requests all missing balls after its last applied sequence. Never treat a stale score as a live result.
- The browser's PWA install prompt or its Install/Add to Home Screen menu is available according to device/browser support. The app offers an Install app control when the browser supplies the event.
- Voice: open Ask the match and choose Speak your question; permit microphone access. Browser speech recognition fills the editable text question, then click Ask the match. Transcription may depend on browser services/network and is not available in every browser. It does not upload a recording to Krikbuzz's backend.
- Wicket alerts: configure VAPID secrets and enable Push in Backend V2, use localhost/HTTPS, sign in, and select **Enable on this device** under Wicket alerts. Permit notifications. The browser receives the backend's Web Push payload and opens the relevant match when the notification is clicked. The page lists server-side subscriptions for this account; Remove deletes the selected subscription. In a shared browser, remove subscriptions before handing the device to another user. No push endpoint/key is stored in the score cache.

Only public score data is cached (bounded latest-eight match entries; recent deliveries capped). Auth, private chat, predictions, admin data and API responses are not cached by the service worker. JWT/refresh token remain in memory; a full page reload requires sign-in again. Offline mode is read-only. Private operations require the live API.

### Groq/Gemini

Configure provider API keys **only in Backend V2**. Angular simply calls the existing Ask/chat endpoints and receives commentary updates. If the backend provider is unavailable or throttled, chat is deliberately rejected with 503, not published unmoderated. A 422 indicates blocked abuse; 429 indicates rate limits. No frontend change can repair exhausted AI quota. The 24/7 demo requires sufficient provider capacity; fallback commentary is not proof of AI generation.

## 4. Source structure

```text
Frontend/
├── angular.json
├── proxy.conf.json
├── package.json / package-lock.json
├── public/                   manifest and application icons
├── src/
│   ├── main.ts               bootstrap and production service worker registration
│   ├── styles.css            responsive theme and layout
│   └── app/
│       ├── core shell/routes
│       ├── models/           API contracts and deterministic scoreboard reducer
│       ├── services/         auth, matches, live WS, SignalR chat,
│       │                     admin, push, offline snapshots, preferences
│       └── pages/            auth, fixtures, match centre, admin
├── tools/                    PWA generator and local production preview
├── tests/                    unit, proxy, WebSocket and browser tests
└── docs/VERIFICATION.md       observed testing results and limitations
```

Data flow: Angular standalone pages → typed services → HttpClient / native WebSocket / SignalR → Angular proxy or production reverse proxy → Backend V2 API → application service layer → repository → SQL Server. No duplicated server permissions or business validation in the UI.

Initial live state uses the server's atomic snapshot or a saved local score and cursor. Native WebSocket reconnect sends the last sequence. The reducer ignores duplicates and rejects a gap, then retries from the last valid sequence. The feed retains a bounded recent window; the scoreboard includes all deliveries already applied to the snapshot. In actual deployment, maintain a durable backend database and sequence history.

## 5. Tests

```powershell
npm test
npm run build
```

For the live load probe with a running backend (read-only):

```powershell
$env:API_URL = "http://localhost:4200"
npm run test:live
```

The separate contract fixture is a test-only mock, NOT an alternative production backend. Stop your actual backend and run `npm run mock:api` in one terminal, `npm start` in another, and `npm run test:proxy` in a third. Use `tests/browser_smoke.py` with Python Playwright and a Chromium executable to run the browser fixture. See source for environment variables.

The real Backend V2 integration test `npm run test:backend-v2` and `tests/browser_backend_v2.py` create team, match, fan and delivery records and expect Push disabled and no configured AI. Run them only against a disposable test database, not your existing tournament data. Set `TEST_ADMIN_EMAIL` and `TEST_ADMIN_PASSWORD` in the environment; no credentials are committed.

## 6. Deploy

Serve `dist/krikbuzz-live/browser/` from your HTTPS frontend host. Route `/api/`, `/ws`, `/hubs/` and `/.well-known/` to Backend V2; support WebSocket upgrade and long-lived connections. All other non-file paths fall back to index.html. Use a real reverse proxy/gateway (e.g. IIS, Nginx, Azure). Serve sw.js and index.html with revalidation; hashed static assets can be cached. Relative API paths and the production build assume a shared origin at the root, not a separate API origin or subfolder. Angular development proxy is not used in a static deployment. See backend deployment instructions regarding public SQL Server access, Redis, TLS, signing-key protection and secrets.

Do not expose localhost SQL Server directly to public networks. Do not put Groq or VAPID private keys in Angular code.
