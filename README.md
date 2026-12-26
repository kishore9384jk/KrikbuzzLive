# Krikbuzz Live V2

A real-time, mobile-first cricket match centre built using Angular, ASP.NET Core, SQL Server and Groq AI.

## Features

- Live scoreboard with ball-by-ball commentary
- Automatic WebSocket reconnection and missed delivery replay
- JWT authentication with Fan and Admin roles
- Over predictions and live leaderboard
- Real-time fan chat with AI moderation
- AI-powered Ask the Match
- Admin dashboard for match, team and squad management
- Manual and automatic match simulation
- AI innings highlights
- Wicket push notification support
- PWA offline scorecard support
- Voice-based match questions

## Application Screenshots

### Live Match Centre
![Live Match Centre](screenshots/live-score.png)

### Scorecard
![Scorecard](screenshots/scorecard.png)

### Predictions and Leaderboard
![Predictions](screenshots/predictions.png)

### Ask the Match
![AI Assistant](screenshots/ask-ai.png)

### Admin Dashboard
![Admin Dashboard](screenshots/admin-dashboard.png)

### Match Management
![Match Management](screenshots/match-management.png)

### Mobile Interface
![Mobile View](screenshots/mobile-view.png)

## WebSocket Performance Testing

- Concurrent WebSocket clients: 50
- Maximum delivery latency: 278.9 ms
- Worst arrival spread: 7.4 ms
- Ordered reconnection replay: Passed
- Test environment: Local ASP.NET Core and SQL Server

![Load Test](screenshots/load-test.png)

## Technology Stack

| Layer | Technology |
|---|---|
| Frontend | Angular, TypeScript |
| Backend | ASP.NET Core Web API |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | JWT, RSA, JWKS |
| Real-time | WebSockets, SignalR |
| Artificial Intelligence | Groq AI |
| Architecture | Clean Architecture, Repository Pattern |

## Project Structure

```text
KrikbuzzLive/
├── Backend/
│   ├── Krikbuzz.Live.API/
│   ├── Krikbuzz.Live.Application/
│   ├── Krikbuzz.Live.Domain/
│   └── Krikbuzz.Live.Infrastructure/
├── Frontend/
└── README.md
```

## Getting Started

### Prerequisites

- Compatible .NET SDK
- Node.js and npm
- SQL Server
- SQL Server Management Studio
- Groq API key

### Backend Setup

Navigate to the API project and restore dependencies.

```powershell
cd Backend/Krikbuzz.Live.API
dotnet restore
```

Configure the SQL Server connection string in the appropriate configuration file. Follow the backend database and migration instructions.

Configure local secrets:

```powershell
dotnet user-secrets set "Groq:ApiKey" "YOUR_API_KEY"
dotnet user-secrets set "Groq:Model" "YOUR_AVAILABLE_MODEL_ID"
dotnet user-secrets set "AI:BackgroundEnabled" "true"
```

Configure the admin credentials and optional VAPID keys securely using user secrets.

Start the backend:

```powershell
dotnet run
```

### Admin Account Configuration

Configure the administrator account using .NET User Secrets.

Run these commands inside `Backend/Krikbuzz.Live.API`:

```powershell
dotnet user-secrets set "Admin:Email" "admin@krikbuzz.live"
dotnet user-secrets set "Admin:Password" "YOUR_STRONG_ADMIN_PASSWORD"
```

Replace the password placeholder with your own strong password.

Start the backend to initialize the administrator account if it does not already exist.

### Admin Login

| Field | Value |
|---|---|
| Email | admin@krikbuzz.live |
| Password | Password configured in User Secrets |
| Role | Admin |
| Dashboard | http://localhost:4200/admin |

The admin dashboard allows administrators to:

- Create and schedule matches.
- Manage teams and player squads.
- Start matches and simulate deliveries.
- Monitor AI provider diagnostics.
- Manage user roles.
- Monitor platform statistics.

### Fan Login

Fans can create their own accounts using the **Join free** option.

No predefined credentials are required.

### Security Note

Administrator passwords and API keys are stored securely outside the repository. Existing administrator passwords are not necessarily reset by changing the startup configuration.

### Frontend Setup

From the repository root:

```powershell
cd Frontend
npm install
npm start
```

Open http://localhost:4200.

Ensure proxy.conf.json targets the running backend.

### Production Preview

For testing PWA and push notifications:

```powershell
npm run build
npm run preview
```

## API Endpoints

| Method | Endpoint |
|---|---|
| GET | /api/health |
| POST | /api/auth/signup |
| POST | /api/auth/login |
| GET | /api/matches |
| GET | /api/matches/{id}/balls?since=0 |
| POST | /api/matches/{id}/predictions |
| GET | /api/matches/{id}/leaderboard |
| POST | /api/matches/{id}/chat |
| POST | /api/matches/{id}/ask |
| POST | /api/matches/{id}/simulate |

WebSocket connection:

```text
/ws?matchId=demo&since=0
```

## Engineering Highlights

- Persistent delivery sequence numbers
- Ordered replay after reconnection
- Non-blocking background AI commentary
- Predictions locked when an over starts
- Server-side role authorization
- AI answers grounded in stored match data

## Testing and Deployment

The repository includes automated tests and load-testing utilities.

Public deployment, production-scale performance validation and complete per-ball AI coverage require further verification.

## Releases

- V1.0.0 — Initial real-time cricket match centre
- V2.0.0 — Enhanced frontend, admin management, Groq AI and bonus features

## Security

API keys, RSA private keys, VAPID private keys and admin credentials must never be committed to GitHub.

## Requirement Coverage

### Mandatory Requirements

| ID | Requirement | Status | Verification |
|---|---|---|---|
| M1 | Authentication and roles | Implemented | Fan and admin login tested locally |
| M2 | Live feed and scorecard | Implemented | SQL Server persistence and live score updates observed |
| M3 | Realtime and reconnection | Passed locally | 50 clients, 278.9 ms maximum latency, ordered replay |
| M4 | Predictions and leaderboard | Implemented | Predictions and leaderboard observed; all scoring cases need verification |
| M5 | Fan chat and AI moderation | Implemented | Normal chat tested; abuse and rate-limit verification pending |
| M6 | AI commentary and grounded Q&A | Partially verified | Groq commentary and grounded answers observed; full AI coverage pending |
| M7 | Responsive product quality | Implemented | Desktop and mobile UI available |

### Good-to-Have Features

| ID | Requirement | Status |
|---|---|---|
| G1 | Redis multi-instance scaling | Implemented; two-instance testing pending |
| G2 | AI innings summary | Implemented; full verification pending |

### Bonus Features

| Feature | Status |
|---|---|
| Wicket push notifications | Implemented; actual notification delivery requires verification |
| PWA offline scorecard | Implemented; complete offline testing requires verification |
| Voice-based Ask the Match | Implemented; browser microphone testing pending |
| Admin match management | Tested locally |
| Teams and squad management | Implemented |
| AI provider diagnostics | Tested locally |
| Dark and light themes | Implemented |

## Additional Documentation

- [System Architecture](ARCHITECTURE.md)
- [Environment Configuration](.env.example)
- [AI Usage Log](AI_USAGE_LOG.md)

## Deployment Status

Local development and WebSocket load testing completed.
Public deployment and public-endpoint verification are pending.

## Live Demo

**Live Application:** https://krikbuzz-live-v2-abffcgctgtamh8gh.koreacentral-01.azurewebsites.net/

**Deployment:**
- Frontend: Angular
- Backend: ASP.NET Core .NET 10
- Hosting: Azure App Service (Linux B1)
- Database: Azure SQL Database
- AI Provider: Groq
- Region: Korea Central (App Service)
- Communication: HTTPS, WebSockets and SignalR
