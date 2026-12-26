\# Krikbuzz Live V2 — System Architecture



\## 1. Architecture Overview



Krikbuzz Live is a mobile-first, real-time cricket match centre built using Angular, ASP.NET Core Web API, SQL Server and Groq AI.



The application follows Clean Architecture with a Service Layer, Repository Pattern, dependency injection and DTO-based communication.



```mermaid

flowchart TD

&#x20;   A\[Fans and Administrators] --> B\[Angular Frontend]

&#x20;   B --> C\[Angular Services]

&#x20;   C -->|REST API and JWT| D\[ASP.NET Core API]

&#x20;   C <-->|WebSocket and SignalR| E\[Realtime Services]

&#x20;   D --> F\[Application Services]

&#x20;   F --> G\[Domain Models and Business Rules]

&#x20;   F --> H\[Repository Interfaces]

&#x20;   H --> I\[Infrastructure Repositories]

&#x20;   I --> J\[EF Core DbContext]

&#x20;   J --> K\[(SQL Server)]

&#x20;   L\[Ball Simulator] --> F

&#x20;   K --> E

&#x20;   M\[Background AI Worker] --> K

&#x20;   M --> N\[Groq AI]

&#x20;   F --> N

&#x20;   M --> E

&#x20;   O\[Wicket Push Worker] --> K

&#x20;   O --> P\[Browser Push Service]

&#x20;   P --> B

```



\## 2. Application Layers



| Layer | Responsibility |

|---|---|

| Presentation | Angular pages, services, models and route guards |

| API | Controllers, middleware, authentication and WebSocket endpoints |

| Application | DTOs, interfaces, validation and business services |

| Domain | Cricket entities and business rules |

| Infrastructure | EF Core, repositories, AI providers, security and background services |

| Database | Persistent match, user and engagement data |



The Domain layer remains independent of the UI and database implementation. Dependency injection connects application interfaces with infrastructure implementations.



\## 3. Database Data Model



```mermaid

erDiagram

&#x20;   USER ||--o{ REFRESH\_TOKEN : owns

&#x20;   USER ||--o{ PREDICTION : submits

&#x20;   USER ||--o{ CHAT\_MESSAGE : sends

&#x20;   USER ||--o{ CHAT\_RATE\_ATTEMPT : creates

&#x20;   USER ||--o{ WICKET\_SUBSCRIPTION : registers

&#x20;   TEAM ||--o{ PLAYER : contains

&#x20;   TEAM ||--o{ MATCH : participates

&#x20;   MATCH ||--o{ INNINGS : contains

&#x20;   MATCH ||--o{ BALL : records

&#x20;   INNINGS ||--o{ BALL : contains

&#x20;   PLAYER ||--o{ BALL : participates

&#x20;   MATCH ||--o{ PREDICTION : receives

&#x20;   MATCH ||--o{ CHAT\_MESSAGE : contains

&#x20;   MATCH ||--o{ WICKET\_SUBSCRIPTION : tracks

&#x20;   INNINGS ||--o| INNINGS\_INSIGHT : summarized\_by

```



\### Important Entities



| Entity | Purpose |

|---|---|

| User | Account, password hash and role |

| RefreshToken | Hashed refresh token and rotation information |

| SigningKey | Public key metadata and protected private-key reference |

| Team | Cricket team information |

| Player | Player details and batting order |

| Match | Teams, match status, schedule and simulation settings |

| Innings | Batting and bowling team information |

| Ball | Sequence, runs, extras, wickets and commentary |

| Prediction | Predicted over bucket, scoring status and points |

| ChatMessage | Moderated fan messages |

| ChatRateAttempt | Chat rate-limiting records |

| InningsInsight | Three innings highlights and AI generation status |

| WicketSubscription | Browser push subscription information |



\### Database Constraints



\- Unique user email.

\- Unique ball sequence per match: `(MatchId, Seq)`.

\- Unique innings number per match.

\- Unique prediction per user, match, innings and over.

\- Foreign keys ensure relational integrity.

\- Indexed sequence numbers support efficient replay queries.



\## 4. Real-Time Delivery and Reconnection



```mermaid

sequenceDiagram

&#x20;   participant S as Ball Simulator

&#x20;   participant DB as SQL Server

&#x20;   participant W as WebSocket Hub

&#x20;   participant F as Angular Fan



&#x20;   S->>DB: Commit delivery with next sequence

&#x20;   DB-->>W: Read newly committed ball

&#x20;   W-->>F: Ball event with sequence number

&#x20;   F->>F: Update scoreboard and last sequence

&#x20;   Note over F: Network disconnected

&#x20;   S->>DB: Continue storing deliveries

&#x20;   F->>W: Reconnect using last received sequence

&#x20;   W->>DB: Fetch missing deliveries

&#x20;   DB-->>W: Ordered replay

&#x20;   W-->>F: Missed deliveries followed by live events

```



The always-live demo match uses the ID `demo`. Its simulator produces deliveries approximately every 2.5 seconds under normal operation.



The backend maintains one database tailer per active match per process instead of one database reader per WebSocket connection. Bounded subscriber channels prevent slow fans from blocking other clients.



The client tracks its last confirmed sequence, ignores duplicates and reconnects if a sequence gap is detected.



\## 5. Authentication and Authorization



\- ASP.NET Core password hashing protects user passwords.

\- RS256 JWT access tokens authenticate API requests.

\- JWKS exposes public signing keys for verification.

\- Private signing keys remain protected on the server.

\- Refresh tokens are hashed and rotated.

\- Fan and Admin authorization is enforced on backend endpoints.

\- Only administrators can manage matches and manually simulate balls.



\## 6. Prediction System



Fans predict the next eligible over using three buckets:



\- 0–5 runs

\- 6–10 runs

\- 11+ runs



Predictions lock when the over starts. Database constraints and server validation prevent duplicate predictions.



Scoring rules:



| Result | Points |

|---|---:|

| Correct bucket | 10 |

| Adjacent bucket | 3 |

| Incorrect non-adjacent bucket | 0 |



Completed overs trigger prediction scoring and leaderboard updates.



\## 7. AI Integration



Groq is the primary LLM provider. Gemini is also supported through the provider gateway.



\### Commentary



Balls are committed and delivered immediately. Background workers generate AI-assisted, fact-bound commentary independently of the live score feed.



If AI is unavailable, deterministic commentary remains visible. Failed AI generation is not marked as successful.



\### Ask the Match



Match statistics are calculated from stored match data. Supported questions use grounded facts. Unsupported questions are refused instead of inventing statistics.



\### Chat Moderation



Messages are checked before publication. Abusive content returns HTTP 422. The system permits at most five chat attempts per ten seconds.



If AI moderation is unavailable, chat fails closed with HTTP 503 rather than publishing unmoderated content.



\## 8. Bonus Features



\- PWA service worker and offline public scorecard.

\- Voice transcription for Ask the Match.

\- Web Push subscriptions for wicket notifications.

\- Three innings highlights.

\- Optional Redis-based multi-instance communication.



Offline scorecards are marked as stale, and private authenticated data is not cached by the service worker.



\## 9. Architecture Decisions and Trade-offs



| Decision | Reason | Trade-off |

|---|---|---|

| SQL Server | Relational integrity, transactions and persistence | Requires database infrastructure |

| Native WebSocket | Efficient real-time ball delivery | Reconnect and replay logic must be implemented |

| SignalR | Real-time chat and event grouping | Additional connection infrastructure |

| RS256 JWT | Public-key verification and JWKS support | Signing-key management is more complex |

| Background AI | AI does not block score delivery | Commentary may arrive later |

| Layered monolith | Easier development, deployment and testing | Individual modules cannot be independently scaled |

| Optional Redis | Cross-instance event propagation | Requires additional infrastructure |



\## 10. Scaling to 100,000 Fans



A single backend instance would eventually be constrained by concurrent connections, memory and outbound network bandwidth.



The proposed production scaling strategy is:



1\. Run multiple API and WebSocket instances.

2\. Enable Redis pub/sub and the SignalR Redis backplane.

3\. Keep a shared durable SQL database.

4\. Use load balancing with WebSocket support.

5\. Optimize replay queries, caching and retention.

6\. Scale background AI and notification workers independently.

7\. Monitor connection counts, latency, database load and provider quotas.



The optional Redis implementation exists, but production multi-instance performance must be verified before claiming large-scale capacity.



\## 11. Verified Local Performance



| Metric | Observed result |

|---|---|

| Concurrent WebSocket clients | 50 |

| Maximum delivery latency | 278.9 ms |

| Worst arrival spread | 7.4 ms |

| Ordered reconnection replay | Passed |



These results were obtained from a local SQL Server-backed test covering three common deliveries and three replayed deliveries. Public deployment performance and sustained high-scale capacity require further testing.



\## 12. Deployment Architecture



The recommended deployment uses Azure App Service, Azure SQL Database and Groq AI.



HTTPS and secure WebSockets are required. Production credentials must be configured using secure application settings rather than committed source files.



The Angular frontend and backend source remain separate. A shared public origin can simplify API routing, WebSocket connectivity and PWA support.



\## 13. Known Limitations



\- AI provider quotas can delay commentary or make moderation temporarily unavailable.

\- Per-ball AI coverage depends on sufficient provider capacity.

\- Browser notification and voice support depend on browser capabilities and permissions.

\- Multi-instance Redis operation and public deployment require additional verification.

