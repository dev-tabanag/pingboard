# PingBoard

## What this project is
PingBoard is a multi-tenant SaaS uptime monitoring platform with **deploy-aware incidents**.

Users sign up, create a workspace (their company), and add URLs to monitor (websites, APIs). A background worker checks each URL on an interval and records status and response time. When a monitor goes down, PingBoard opens an incident, sends alerts, and shows it on a public status page.

**Key differentiator:** workspaces connect GitHub repositories. Every push to the tracked branch is saved as a Deploy. When an incident opens, PingBoard links it to the most recent deploy before the outage, e.g. "API went down 3 minutes after commit a1b2c3 by Angel: 'update auth middleware'".

This is a portfolio project. Prioritize clean, readable, well-structured code over clever code.

## Tech stack
- **Backend:** ASP.NET Core Web API (.NET 10), controllers (MVC-style), EF Core, PostgreSQL (Npgsql)
- **Frontend:** React + Vite + TypeScript, Tailwind CSS, React Router, TanStack Query, Axios, Recharts
- **Real-time:** SignalR (live monitor status on the dashboard)
- **Background jobs:** .NET hosted service (BackgroundService) for running checks
- **Auth:** JWT access tokens + refresh tokens (stored hashed)
- **Billing:** Stripe subscriptions (test mode)
- **Database:** PostgreSQL in Docker (`docker-compose.yml` at repo root)

## Folder structure
```
pingboard/
├── docker-compose.yml              # Postgres + API containers
├── pingboard-frontend/             # React frontend
└── pingboard-backend/
    ├── pingboard-backend.slnx
    ├── Dockerfile                  # Builds the API image (build context = this folder)
    ├── API/                        # Startup project
    │   ├── Controllers/            # Thin controllers
    │   ├── Models/                 # Request/response models (what the API accepts and returns)
    │   ├── Services/               # Business logic (implementations)
    │   │   └── Interfaces/         # Service interfaces (IUserService, ...)
    │   ├── Settings/               # Options classes bound from appsettings (JwtSettings)
    │   ├── Utilities/              # ServiceResult/ServiceError, extensions, helpers
    │   ├── Workers/                # Background monitor checker (not created yet)
    │   └── Program.cs
    └── DataAccess/                 # Class library, referenced by API
        ├── Entities/               # Entity classes (data annotations)
        ├── Enums/
        ├── Configurations/         # IEntityTypeConfiguration<T> classes
        ├── Constants/              # PlanIds (seeded plan GUIDs)
        ├── Exceptions/             # DuplicateEmailException
        ├── Migrations/
        ├── Repositories/           # Repository implementations
        │   └── Interfaces/         # Repository interfaces (IUserRepository, ...)
        └── ApplicationDbContext.cs
```

## Architecture rules
- Controllers are thin: validate input, call a service, return a response model. No EF Core queries in controllers.
- Flow: Controller -> Service (`API/Services`, interface in `API/Services/Interfaces`) -> Repository (`DataAccess/Repositories`, interface in `DataAccess/Repositories/Interfaces`) -> `ApplicationDbContext`. Services never use the DbContext directly.
- Every interface lives in an `Interfaces` folder next to its implementations.
- Never return entity classes from the API. Always map to response models in `API/Models` (e.g. `UserResponse.FromEntity`).
- Request models use data annotations (`[Required]`, `[StringLength]`, ...). `[ApiController]` returns 400 automatically.
- Expected failures (wrong password, not found, conflict, ...) are **returned, not thrown**: services return `ServiceResult` / `ServiceResult<T>` (`Ok(...)` or `Fail(ServiceError.NotFound(...))`, in `API/Utilities`). Controllers inherit `ApiControllerBase` and turn a failed result into a ProblemDetails response with `ErrorResponse(result.Error!)`. Reason: a thrown exception makes the Visual Studio debugger pause on every failed login. Only real bugs/outages throw; they become a 500 via `UseExceptionHandler`.
- Repositories add/change entities but do not save; the service calls `SaveChangesAsync` once so related changes are saved together (all repositories share one scoped DbContext).
- Use `TimeProvider` (not `DateTime.UtcNow`) for the current time in services.
- **Multi-tenancy:** every workspace-owned query must filter by `WorkspaceId`. A user must never see another workspace's data. Verify membership via `WorkspaceMembers`.
- Use async/await for all I/O.
- Use dependency injection for services and repositories.

## Database entities (DataAccess/Entities)
IDs are `Guid`, except `CheckResult.Id` which is `long`. Use `DateTime` in UTC.

- **User**: Id, Email (unique), PasswordHash, FullName, EmailVerified, CreatedAt
- **RefreshToken**: Id, UserId, TokenHash (unique), ExpiresAt, RevokedAt?, CreatedAt
- **UserToken**: Id, UserId, Type (EmailVerification/PasswordReset), TokenHash (unique), ExpiresAt, UsedAt?, CreatedAt
- **Workspace**: Id, Name, PlanId, StripeCustomerId?, StripeSubscriptionId?, SubscriptionStatus (enum), CurrentPeriodEnd?, CreatedAt
- **WorkspaceMember**: WorkspaceId + UserId (composite PK), Role (Owner/Admin/Member), JoinedAt
- **Invitation**: Id, WorkspaceId, Email, Role, TokenHash (unique), InvitedByUserId, ExpiresAt, AcceptedAt?
- **Plan**: Id, Name, MaxMonitors, MinIntervalSeconds, MaxMembers, MaxStatusPages, GitHubIntegration (bool), CheckRetentionDays, PriceMonthly, StripePriceId?. Seed Free/Pro/Business via `HasData`.
- **UptimeMonitor** (table `Monitors`; do NOT name the class `Monitor`, it clashes with System.Threading.Monitor): Id, WorkspaceId, GitHubRepositoryId?, Name, Url, Method (GET/HEAD/POST), RequestHeaders? (jsonb), RequestBody?, FollowRedirects (bool, default true), ExpectedStatusCode, IntervalSeconds, TimeoutSeconds, IsActive, CurrentStatus (Unknown/Up/Down), ConsecutiveFailures (int), LastCheckedAt?, NextCheckAt, CreatedAt
- **CheckResult**: Id (long), MonitorId, CheckedAt, IsUp, StatusCode?, ResponseTimeMs?, ErrorType (None/Dns/Timeout/Ssl/ConnectionRefused/UnexpectedStatus), ErrorMessage?. Raw checks are deleted after the plan's CheckRetentionDays.
- **MonitorDailyStat**: MonitorId + Date (composite PK, `DateOnly`), TotalChecks, UpChecks, AvgResponseTimeMs, MaxResponseTimeMs. Rolled up from CheckResults; used for 90-day uptime and long-range charts.
- **Incident**: Id, MonitorId, SuspectedDeployId?, StartedAt, ResolvedAt? (null = ongoing), ErrorType, ErrorMessage?. Only one ongoing incident per monitor (partial unique index).
- **GitHubRepository**: Id, WorkspaceId, Owner, Name, TrackedBranch (default "main"), WebhookSecret (encrypted), CreatedAt. Unique (WorkspaceId, Owner, Name).
- **Deploy**: Id, GitHubRepositoryId, Source (Push/DeploymentStatus), Environment?, CommitSha, CommitMessage, AuthorName, Branch, CommitUrl, DeployedAt. Unique (GitHubRepositoryId, CommitSha).
- **ProcessedWebhookEvent**: Id, Provider (GitHub/Stripe), EventId (GitHub delivery ID / Stripe event ID), ProcessedAt. Unique (Provider, EventId) so a retried webhook is never processed twice.
- **AlertChannel**: Id, WorkspaceId, Type (Email/Webhook/Discord), Target, IsActive
- **AlertLog**: Id, IncidentId, AlertChannelId, Event (Down/Recovered), Success, Error?, SentAt
- **StatusPage**: Id, WorkspaceId, Slug (unique), Title, IsPublic, CreatedAt
- **StatusPageMonitor**: StatusPageId + MonitorId (composite PK), DisplayName?, SortOrder
- **AuditLog**: Id, WorkspaceId, UserId?, Action, EntityType, EntityId?, Details (jsonb), CreatedAt

### Database conventions
- Store enums as strings (`HasConversion<string>()`).
- Configure entities with `IEntityTypeConfiguration<T>` classes in `DataAccess/Configurations`, not in one huge `OnModelCreating`. They are picked up by `ApplyConfigurationsFromAssembly`.

### Indexes
- Monitors (IsActive, NextCheckAt): worker query
- CheckResults (MonitorId, CheckedAt)
- Incidents (MonitorId, StartedAt); partial unique on MonitorId WHERE ResolvedAt IS NULL
- Deploys (GitHubRepositoryId, DeployedAt)
- WorkspaceMembers (UserId)
- AuditLogs (WorkspaceId, CreatedAt)
- AlertLogs (IncidentId)

### Delete behavior
- Workspace deleted → cascade to everything it owns.
- Monitor deleted → cascade CheckResults, MonitorDailyStats, Incidents, StatusPageMonitors.
- GitHubRepository deleted → Monitors.GitHubRepositoryId set null; cascade Deploys.
- Deploy deleted → Incidents.SuspectedDeployId set null.
- User deleted → AuditLogs.UserId set null; Invitations.InvitedByUserId restrict.

## Auth (JWT)
- `POST /api/auth/register|login|refresh|logout` are anonymous. Everything else needs `Authorization: Bearer <accessToken>`.
- Access token: JWT (HMAC-SHA256), 1 hour (`Jwt:AccessTokenMinutes`), claims `sub` (user ID), `email`, `name`, `jti`. Read the user ID in controllers with `User.GetUserId()`.
- Refresh token: random 64 bytes, only its SHA-256 hash is stored in `RefreshTokens`. 7 days, single use: `/refresh` revokes the old token and issues a new one. Presenting an already-used token revokes all the user's tokens (possible theft).
- Changing the password revokes all refresh tokens.
- Passwords: ASP.NET Core `PasswordHasher<User>` (PBKDF2). Emails are stored trimmed and lower case (`EmailNormalizer`).
- Settings: `Jwt` section (`Issuer`, `Audience`, `AccessTokenMinutes`, `RefreshTokenDays`, `SecretKey`). `SecretKey` (min 32 chars) is in `appsettings.Development.json` for local dev only; production must set `Jwt__SecretKey`. The app fails at startup if it is missing.
- Swagger UI has an "Authorize" button: log in, paste the `accessToken` (without "Bearer").

## Users API (`/api/users`, all need a token)
- Create = `POST /api/auth/register`.
- `GET /api/users`: you + people who share a workspace with you. `GET /api/users/{id}`: only you or a workspace teammate, otherwise 404 (never reveals other tenants' users).
- `GET/PUT/DELETE /api/users/me`, `PUT /api/users/me/password`.
- Changing the email marks it unverified. Deleting an account is refused (409) while the user is the only Owner of a workspace.
- Email verification and password reset (`UserToken`) are not built yet.

## Core behavior
**Monitor worker**
- Runs continuously. Selects active monitors where `NextCheckAt <= now`.
- Sends an HTTP request with the monitor's timeout; records a CheckResult with status code, response time, and classified ErrorType.
- Updates `CurrentStatus`, `LastCheckedAt`, `NextCheckAt = now + IntervalSeconds`.
- Failed check → increment `ConsecutiveFailures`; successful check → reset to 0.
- Up → Down only when `ConsecutiveFailures` reaches 2 (avoids false alarms): open an Incident, link SuspectedDeploy, send "Down" alerts, push SignalR update.
- Down → Up: set `ResolvedAt`, send "Recovered" alerts, push SignalR update.
- A separate daily job rolls CheckResults into MonitorDailyStats and deletes raw checks older than the plan's CheckRetentionDays.

**Deploy linking**
- GitHub webhook → verify `X-Hub-Signature-256` with the repo's WebhookSecret → skip if `X-GitHub-Delivery` is already in ProcessedWebhookEvents → save a Deploy:
  - `push` to TrackedBranch → Source = Push, using the head commit
  - `deployment_status` with state `success` → Source = DeploymentStatus (more accurate: the code actually went live)
- When an incident opens for a monitor with a GitHubRepositoryId, find the latest Deploy for that repo with `DeployedAt` within 30 minutes before `StartedAt`, and set it as SuspectedDeployId.

**Plan limits**
- Enforce MaxMonitors, MinIntervalSeconds, MaxMembers, MaxStatusPages, and GitHubIntegration from the workspace's Plan when creating/updating resources.

**Public status page**
- `GET /api/status/{slug}` is anonymous. Returns the page title, its monitors' current status, 90-day uptime %, and recent incidents.

## Build order
1. Models + AppDbContext + initial migration
2. Auth: register, login, refresh, JWT
3. Workspaces + membership check
4. Monitors CRUD
5. Monitor worker + CheckResults
6. Incidents (open/resolve)
7. Dashboard API: uptime %, response-time chart data
8. React: auth pages, dashboard, monitor list/detail with charts
9. SignalR live updates
10. Email alerts
11. GitHub webhook + Deploys + incident linking
12. Public status page
13. Plans + Stripe billing
14. Docker, GitHub Actions CI, deploy

## Commands
Run from `pingboard-backend/`:
- Run API: `dotnet run --project API` (Swagger UI opens at `http://localhost:5052/swagger`, Development only)
- Add migration: `dotnet ef migrations add <Name> -p DataAccess -s API`
- Update DB: `dotnet ef database update -p DataAccess -s API`

Run from `pingboard-frontend/`:
- Dev server: `npm run dev` (proxies `/api` to the API; the API listens on `http://localhost:5052`, so update the proxy target when the frontend is set up)

Run from repo root:
- Start Postgres only: `docker compose up -d postgres` (host port **5433**, db/user `pingboard`; 5432 is used by a local Postgres)
- Start Postgres + API in containers: `docker compose up -d --build` (API on `http://localhost:5052`; stop it with `docker compose stop api` before running the API from Visual Studio, both use port 5052)
- The API does not apply migrations on startup. Run `dotnet ef database update -p DataAccess -s API` against the running Postgres.

## Progress
- Step 1 done: all entities, `ApplicationDbContext`, `InitialCreate` migration (applied to the Docker Postgres), Dockerfile and docker-compose. Plans Free/Pro/Business are seeded with placeholder limits and prices.
- Swagger UI is set up (Swashbuckle UI over the built-in .NET OpenAPI document).
- Step 2 done: JWT auth (register, login, refresh, logout) and Users CRUD. Tested end to end against Postgres. `WeatherForecastController` is still the template sample and can be deleted.
- Next: step 3, workspaces + membership check.

## Working preferences
- Keep responses direct and to the point.
- Explain briefly when introducing a new concept, since I'm learning.
- Work one build-order step at a time; build and confirm it compiles before moving on.
