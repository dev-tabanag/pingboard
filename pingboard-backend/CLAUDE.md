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
    │   ├── Settings/               # Options classes bound from appsettings (JwtSettings, SmtpSettings, FrontendSettings)
    │   ├── EmailTemplates/         # EmailLayout (shared look) + one builder per email (invitation, member removed)
    │   ├── Utilities/              # ServiceResult/ServiceError, extensions, helpers
    │   ├── Workers/                # Background monitor checker (not created yet)
    │   └── Program.cs
    └── DataAccess/                 # Class library, referenced by API
        ├── Entities/               # Entity classes (data annotations)
        ├── Enums/
        ├── Configurations/         # IEntityTypeConfiguration<T> classes
        ├── Constants/              # PlanIds (seeded plan GUIDs)
        ├── Migrations/
        └── ApplicationDbContext.cs
```

## Architecture rules
- Controllers are thin: validate input, call a service, return a response model. No EF Core queries in controllers.
- Flow: Controller -> Service (`API/Services`, interface in `API/Services/Interfaces`) -> `ApplicationDbContext`. Services query the DbContext directly; there are no repositories.
- **`DataAccess` holds only the database definition:** entities, enums, entity configurations, seed constants (`PlanIds`), migrations and `ApplicationDbContext`. No queries, business logic or helpers go there; they belong in `API/Services` (or `API/Utilities` for shared helpers).
- Every interface lives in an `Interfaces` folder next to its implementations.
- Never return entity classes from the API. Always map to response models in `API/Models` (e.g. `UserResponseModel.FromEntity`).
- Request models use data annotations (`[Required]`, `[StringLength]`, ...). `[ApiController]` returns 400 automatically.
- Expected failures (wrong password, not found, conflict, ...) are **returned, not thrown**: services return `ServiceResult` / `ServiceResult<T>` (`Ok(...)` or `Fail(ServiceError.NotFound(...))`, in `API/Utilities`). Controllers inherit `ApiControllerBase` and turn a failed result into a ProblemDetails response with `ErrorResponse(result.Error!)`. Reason: a thrown exception makes the Visual Studio debugger pause on every failed login. Only real bugs/outages throw; they become a 500 via `UseExceptionHandler`.
- A service changes entities and calls `SaveChangesAsync` once at the end, so related changes are saved together (the DbContext is scoped per request). Shared helpers that change entities without saving live in `API/Utilities` (e.g. `RevokeAllActiveRefreshTokensAsync`).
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

## Team API
- Members (`/api/workspaces/{id}/members`): list (any member), change role (Owner only, Admin or Member), remove (`DELETE .../{userId}`): Owner removes anyone except the Owner, Admin removes Members, anyone except the Owner can remove themselves (leave). The Owner's role and membership can't change.
- Invitations (`/api/workspaces/{id}/invitations`, Owner or Admin): create, list pending, revoke. Owner can invite Admin or Member, Admin only Member. Token = 32 random bytes (Base64Url), only its SHA-256 hash is stored, valid 7 days, single use. Inviting the same email again replaces the old invitation (this is "resend"). Members + open invitations must stay within the plan's `MaxMembers` (409 otherwise); it is checked again on accept.
- `POST /api/invitations/lookup` (anonymous) tells the accept page who invited the person; `POST /api/invitations/accept` (signed in) joins the workspace. The signed-in account's email must equal the invited email (403 otherwise). The token goes in the request body, never the URL path/query of an API call.
- The invitation is saved first, then the email is sent through `IEmailSender` (`SmtpEmailSender`, MailKit, STARTTLS). If sending fails or SMTP is not configured, the response has `emailSent: false` and the readable `inviteLink`, and the app shows the link to copy. SMTP failures are logged, not thrown.
- Removing a member (someone else removes them) emails that person "You were removed from <workspace>" (`MemberRemovedEmailTemplate`, with who removed them and their email). Leaving on your own sends nothing. The removal is saved first; a failed email is logged and never undoes it.
- Emails share one layout, `EmailTemplates/EmailLayout` (light/dark, mobile-friendly, all text HTML-encoded); a new email is a new small template that fills `EmailContent`.
- Email settings: `Smtp` (Host, Port, FromName in appsettings.json; `Username`/`Password` only in user-secrets or `Smtp__*` env vars, never in a file in the repo) and `Frontend:BaseUrl` (links in emails).

## Monitors API
- `/api/workspaces/{id}/monitors`: list and get (any member), create / `PUT {monitorId}` (replaces every field) / `DELETE` / `POST {monitorId}/pause` / `POST {monitorId}/resume` (Owner or Admin; Member gets 403, non-member 404). Every query also filters by `WorkspaceId`, so a monitor id from another workspace is 404.
- New monitors are active with status `Unknown` and `NextCheckAt = now`. Resuming sets `NextCheckAt = now`; shortening the interval pulls `NextCheckAt` forward. Delete cascades check results, incidents and stats.
- Validation lives in the service plus `Utilities/MonitorInputValidator`: http/https only, no `user:pass@` in the URL, name required, expected status 100-599, timeout 1-60 and not longer than the interval, body only with POST, at most 20 headers (valid names, no CR/LF, `Host`/`Content-Length`/... refused).
- SSRF guard: outside Development, internal targets are refused with 400: `localhost`, names without a dot, `.local/.internal/.lan/...`, and IPs in private, loopback, link-local (cloud metadata), CGNAT and reserved ranges, IPv4-mapped IPv6 and decimal forms like `http://2130706433`. In Development they are allowed so you can monitor local apps. **The worker (step 5) must check the resolved IP again when it connects**, because a public name can resolve to a private address (DNS rebinding).
- Plan limits: `MaxMonitors` (409 when reached) and `MinIntervalSeconds` (409 when the interval is shorter). `WorkspaceResponseModel` carries `maxMonitors` and `minIntervalSeconds` so the UI can explain them.
- Request headers and body are stored as given (headers in jsonb) and returned only to Owners and Admins, because they often hold API tokens. Members get null.
- Note: `dotnet run` uses `launchSettings.json`, which forces `Development`. To test Production behavior locally use `--no-launch-profile` with `ASPNETCORE_ENVIRONMENT=Production`.

## Monitor worker (built, step 5)
- `Workers/MonitorWorker` (a `BackgroundService`) polls every `MonitorWorker:PollIntervalSeconds` (default 2), takes only as many due monitors as there are free slots (`MaxConcurrentChecks`, default 20), and runs the checks in parallel. Turn it off with `MonitorWorker:Enabled=false` (useful in tests that create monitors).
- `IMonitorCheckService.ClaimDueAsync` selects due active monitors with `FOR UPDATE SKIP LOCKED` in a transaction and leases them (`NextCheckAt = now + timeout + 30s`), so several API instances never check the same monitor. A crashed instance's monitors are simply checked again when the lease runs out. `RecordAsync` saves the `CheckResult`, updates `CurrentStatus` / `ConsecutiveFailures` / `LastCheckedAt` and schedules `NextCheckAt`.
- Status rule: success resets failures and sets Up. A failure increments; Down only at 2 in a row. After the first failure the next check comes after `min(interval, RetryDelaySeconds=30)` to confirm it quickly. `RecordAsync` returns a `MonitorStatusChange`; the worker logs it. **Step 6 hooks in there** (Up -> Down opens an incident, Down -> Up resolves it).
- `IMonitorChecker` (`MonitorChecker`, singleton, two shared `HttpClient`s: follow redirects or not, max 5): sends the method/headers/body, 'PingBoard-Monitor/1.0' user agent, per-monitor timeout, reads only the headers. Up = status equals `ExpectedStatusCode`. Failures are classified: `Timeout`, `Dns`, `ConnectionRefused`, `Ssl` (certificates are validated), `UnexpectedStatus`, `Blocked`, `Other`, each with a short message.
- SSRF: the checker does its own connect (`SocketsHttpHandler.ConnectCallback`): it resolves the name, refuses private/internal addresses (`MonitorInputValidator.IsInternalAddress`), then connects to that exact IP, IPv4 first with 5 s per address. Redirect hops go through the same callback. Outside Development a name that resolves to 127.0.0.1 (e.g. `localtest.me`) or a redirect into a private address gives `Blocked`. Development allows internal addresses.
- `GET .../monitors/{id}/checks?limit=50` (any member): 24 h uptime %, average response, 24 hourly averages for the chart, and the newest checks. `MonitorResponseModel` also carries `lastStatusCode`, `lastResponseTimeMs`, `lastErrorMessage`.
- `PlanLimits:EnforceMinInterval` (default true; `false` in `appsettings.Development.json`) lets Development use intervals down to 10 s. `PlanLimitSettings.GetMinIntervalSeconds(plan)` is the one place that decides the effective minimum (also reported on the workspace for the UI).
- Not done yet: the daily job that rolls checks into `MonitorDailyStats` and deletes raw checks past the plan's retention (CheckResults grow until then).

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
- Step 3 done: workspaces (`/api/workspaces`: list, get, create, rename, delete) and the membership check. `IWorkspaceAccessService.GetMembershipAsync(userId, workspaceId, minimumRole)` is the reusable check: not a member = 404, too low a role = 403. Creating a workspace puts it on the Free plan and makes the creator its Owner. Rename needs Admin or higher, delete needs Owner. Tested end to end with two users (tenant isolation, Member role gets 403, delete cascades). Repositories were removed afterwards: `UserService`, `AuthService`, `WorkspaceService` and `WorkspaceAccessService` all query `ApplicationDbContext` directly, and `DataAccess` contains only the database definition.
- Invitations and team management done: members list, change role, remove/leave, email invitations over SMTP (Gmail App Password in user-secrets), accept flow. Tested end to end with real SMTP delivery (invite, replace, lookup, accept as the wrong and right user, single use, role rules, plan limit, tenant isolation).
- Free plan allows 1 member (placeholder limit), and the limit is enforced again. To skip it for a demo, add `"PlanLimits": { "EnforceMemberLimit": false }` to `appsettings.Development.json` (default is `true`), or upgrade one workspace with: `UPDATE "Workspaces" SET "PlanId"='00000000-0000-0000-0000-000000000002' WHERE "Id"='<workspace id>';`
- Step 4 done: monitors CRUD with pause/resume, SSRF guard, plan limits and role rules (see Monitors API). Tested end to end in Production and Development mode (all internal URL forms, limits, roles, tenant isolation, secrets hidden from Members) and in a real browser on the frontend. Nothing checks the monitors yet.
- Step 5 done: the monitor worker (see Monitor worker). Tested end to end against real Postgres with a controllable local target and real sites: Up/Down, the 2-failures rule, recovery, every error type, redirects, POST body and headers, pause/resume, two API instances at once (no double checks), SSRF protection in Production mode (including a public name that resolves to 127.0.0.1 and a redirect into loopback), and in a real browser.
- Next: step 6, incidents (open on Up -> Down, resolve on Down -> Up, link the suspected deploy later).

## Working preferences
- Keep responses direct and to the point.
- Explain briefly when introducing a new concept, since I'm learning.
- Work one build-order step at a time; build and confirm it compiles before moving on.
