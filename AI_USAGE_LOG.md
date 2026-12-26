\# AI Usage Log — Krikbuzz Live



\## 1. AI Tools Used



| Tool | Purpose |

|---|---|

| ChatGPT | Architecture design, code generation, debugging, UI improvements, documentation and testing guidance |

| Gemini API | Initial commentary, moderation and match Q\&A integration |

| Groq API | Primary runtime AI provider in V2 |



\## 2. Development Assistance



| Area | AI Assistance |

|---|---|

| Backend | Clean Architecture, repository pattern, DTOs, EF Core and service implementation |

| Authentication | JWT Bearer, RSA signing, JWKS and role authorization |

| Realtime | WebSocket fan-out, sequence tracking and reconnection replay |

| Frontend | Angular components, service layer, responsive UI and admin dashboard |

| AI integration | Provider configuration, grounded answers and background commentary |

| Bonus features | PWA, voice input and push notification implementation |

| Testing | Contract tests, load-testing utility and manual testing guidance |

| Documentation | README, architecture diagrams and deployment guidance |



ChatGPT generated substantial portions of the application code.

The project was developed through an iterative AI-assisted workflow.



\## 3. Developer Contributions



\- Selected Angular, ASP.NET Core and SQL Server.

\- Specified project requirements and architecture preferences.

\- Configured the local development environment.

\- Configured SQL Server and database migrations.

\- Configured AI provider credentials using .NET User Secrets.

\- Executed the application and tested features locally.

\- Investigated runtime and configuration errors.

\- Executed the 50-client WebSocket load test.

\- Managed Git commits, releases and repository documentation.



\## 4. Problems Encountered



\### Gemini API Rate Limits



Gemini returned HTTP 429 errors, causing AI moderation

to become unavailable.



Groq support was introduced in V2 to provide an alternative

AI provider. Background AI work remains independent of

live score delivery.



\### Missing JWT Signing Key



A missing local RSA private-key file caused an authentication

failure. The issue highlighted the need to preserve protected

signing-key storage when upgrading or moving the application.



\### WebSocket Disconnection



The application was tested by temporarily disabling browser

network access and reconnecting. The scoreboard synchronized

with the current match state after reconnection.



\### GitHub Documentation



Screenshot filenames and Markdown formatting required

corrections before appearing correctly on GitHub.



\## 5. AI Guardrails



\- Match facts are obtained from stored database records.

\- Unsupported match questions are refused.

\- AI commentary is processed outside the live delivery path.

\- Abusive content is checked before chat publication.

\- Provider failure does not permit unmoderated chat.

\- API credentials are kept outside frontend source code.



\## 6. Verified Performance



| Metric | Result |

|---|---|

| Concurrent WebSocket clients | 50 |

| Maximum delivery latency | 278.9 ms |

| Worst arrival spread | 7.4 ms |

| Ordered reconnect replay | Passed |



The load test was executed locally against the running

ASP.NET Core backend. These results do not establish

public deployment or 100,000-user capacity.



\## 7. Limitations



\- AI generation depends on provider availability and quota.

\- Full per-ball AI coverage requires sufficient capacity.

\- Public deployment requires additional verification.

\- Multi-instance Redis scaling requires further testing.



\## 8. AI Usage Declaration



AI tools were used extensively to assist development,

generate code, investigate errors and prepare documentation.



The developer is responsible for reviewing the implementation,

validating its behaviour and explaining the technical decisions

during the walkthrough.

