# krikbuzz-client

Angular (standalone, v22) frontend for Krikbuzz Live. Phase 1: landing page and API connectivity check.

## Prerequisites
Node.js 22 LTS or newer (npm 10+). Optional global CLI: `npm install -g @angular/cli`

## Run
```
npm install
npm start        # same as ng serve, http://localhost:4200
```
Start the backend first (https profile, port 7149).

## Proxy
`proxy.conf.json` forwards `/api/*` to `https://localhost:7149` and is wired into `angular.json` (`serve.options.proxyConfig`). Services use relative URLs (`/api/health`; base in `src/environments`). `"secure": false` lets the proxy accept the ASP.NET dev certificate. If you change the backend port in `launchSettings.json`, update `proxy.conf.json` too.

## Connectivity test
Open http://localhost:4200. The badge shows **Checking API…**, then **Connected** (backend returned `{"status":"ok"}`) or **Disconnected**. You can also open http://localhost:4200/api/health directly.

## Build
`npm run build` outputs to `dist/krikbuzz-client`.

## Structure
`src/app/core` (services, guards, interceptors) · `shared` (components, models) · `features` (home)
