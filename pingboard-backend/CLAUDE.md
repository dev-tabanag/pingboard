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
    │   ├── Hubs/                   # SignalR hubs (LiveHub)
    │   ├── Models/                 # Request/response models: data only, no logic
    │   ├── Services/               # Business logic (implementations)
    │   │   └── Interfaces/         # Service interfaces (IUserService, ...)
    │   ├── Settings/               # Options classes bound from appsettings (JwtSettings, SmtpSettings, FrontendSettings)
    │   ├── EmailTemplates/         # EmailLayout (shared look) + one builder per email (invitation, member removed, monitor alert)
    │   ├── Utilities/              # ServiceResult/ServiceError, extensions, helpers
    │   ├── Workers/                # Background jobs: MonitorWorker (checks), AlertWorker (emails), MaintenanceWorker (rollup + retention)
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
- **File and class names:** every file in `API/Models` ends in `Model` (`MonitorResponseModel`, `IncidentStatusFilterModel`), every service class in `API/Services` ends in `Service` and its interface is `I<Name>Service` (`MonitorCheckerService`, `IMonitorCheckerService`, `PasswordHasherService`, `SmtpEmailSenderService`). Mapper classes in `API/Utilities` end in `Mapper`, and a class keeps the name of its file.
- Never return entity classes from the API. Always map to response models in `API/Models`. **Models are data only: properties and attributes, no methods or mapping logic.** The entity -> model mapping is a private method in the service that uses it (e.g. `ToResponse` in `MonitorService`); a mapping used by more than one service is a small static class in `API/Utilities` (`UserMapper`, `CheckResultMapper`, `WorkspaceMapper`).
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
- The invitation is saved first, then the email is sent through `IEmailSenderService` (`SmtpEmailSenderService`, MailKit, STARTTLS). If sending fails or SMTP is not configured, the response has `emailSent: false` and the readable `inviteLink`, and the app shows the link to copy. SMTP failures are logged, not thrown.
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
- Status rule: success resets failures and sets Up. A failure increments; Down only at 2 in a row. After the first failure the next check comes after `min(interval, RetryDelaySeconds=30)` to confirm it quickly. `RecordAsync` returns a `MonitorStatusChange` (with `OpenedIncidentId` / `ResolvedIncidentId`); the worker logs it. Incidents (step 6) are opened and resolved inside `RecordAsync` itself, see Incidents. The worker then sends the live update (see Live updates).
- `IMonitorCheckerService` (`MonitorCheckerService`, singleton, two shared `HttpClient`s: follow redirects or not, max 5): sends the method/headers/body, 'PingBoard-Monitor/1.0' user agent, per-monitor timeout, reads only the headers. Up = status equals `ExpectedStatusCode`. Failures are classified: `Timeout`, `Dns`, `ConnectionRefused`, `Ssl` (certificates are validated), `UnexpectedStatus`, `Blocked`, `Other`, each with a short message.
- SSRF: the checker does its own connect (`SocketsHttpHandler.ConnectCallback`): it resolves the name, refuses private/internal addresses (`MonitorInputValidator.IsInternalAddress`), then connects to that exact IP, IPv4 first with 5 s per address. Redirect hops go through the same callback. Outside Development a name that resolves to 127.0.0.1 (e.g. `localtest.me`) or a redirect into a private address gives `Blocked`. Development allows internal addresses.
- `GET .../monitors/{id}/checks?limit=50` (any member): 24 h uptime %, average response, 24 hourly averages for the chart, and the newest checks. `MonitorResponseModel` also carries `lastStatusCode`, `lastResponseTimeMs`, `lastErrorMessage`.
- `PlanLimits:EnforceMinInterval` (default true; `false` in `appsettings.Development.json`) lets Development use intervals down to 10 s. `PlanLimitSettings.GetMinIntervalSeconds(plan)` is the one place that decides the effective minimum (also reported on the workspace for the UI).
- The daily rollup and the retention delete are done by the `MaintenanceWorker` (see Statistics and dashboard).

## Incidents (built, step 6)
- The lifecycle lives in `MonitorCheckService.RecordAsync`, in the same `SaveChanges` as the `CheckResult` and the monitor's status, so a monitor can never be Down without an incident (a crash can't leave them out of sync). The worker only logs.
- **Open:** whenever the monitor is Down after a check and has no ongoing incident (Up -> Down, Unknown -> Down, or a monitor that was already Down). `ErrorType`/`ErrorMessage` come from the check that confirmed Down. `StartedAt` is the time of the **first failed check of the streak**, not the confirming one (that is one retry later), because deploy linking compares against it.
- **Resolve:** a successful check on a monitor that was Down sets `ResolvedAt` on the ongoing incident. Repeated failing checks while Down never create a second one (also guarded by the partial unique index).
- Pausing a Down monitor leaves its incident ongoing (it did not recover); deleting the monitor deletes its incidents (cascade).
- `GET /api/workspaces/{id}/incidents` (any member, read only): `?status=All|Ongoing|Resolved&monitorId=&limit=50(1-100)&offset=0`, newest first. Returns `{ items, total, ongoingCount }`; `total` matches the filters, `ongoingCount` is the whole workspace. An unknown/foreign `monitorId` is 404, a bad `status` is 400.
- `GET /api/workspaces/{id}/incidents/{incidentId}`: the incident plus the checks recorded while it lasted (newest first, max 100). An incident has no `WorkspaceId`; every query filters through `Monitor.WorkspaceId`, so another workspace's incident id is 404.
- Items carry `monitorName`, `monitorUrl`, `isOngoing`, `durationSeconds` (so far, if ongoing), `errorType` and `suspectedDeploy` (null when no deploy is linked, see GitHub deploys).
- No migration was needed: the `Incidents` table and its indexes came with `InitialCreate`.

## GitHub deploys (built, step 11)
- **Repositories:** `/api/workspaces/{id}/repositories` (list any member; connect, edit, new secret, delete Owner or Admin; at most 10; names unique ignoring case). Edit sends `trackedBranch` and the full `monitorIds` list (same workspace only; a monitor has one repository). `GET .../deploys` lists the newest ones.
- **Secrets:** random 32 bytes (hex), shown once, stored AES-GCM encrypted (`ISecretProtectorService`, `Encryption:Key`), never logged.
- **Webhook:** `POST /api/webhooks/github/{repositoryId}`, anonymous, raw body (form binding disabled so form-encoded deliveries keep their bytes), 5 MB limit. Signature first, then `repository.full_name`, then the event. Delivery ids are stored as `{repositoryId}:{delivery}` in ProcessedWebhookEvents, saved with the deploy.
- **What counts:** a push to the tracked branch (head commit). A successful `deployment_status` for a known commit, the tracked branch, or a production deployment by SHA; preview environments are ignored. `DeployedAt` is when PingBoard received it. A deploy already blamed for an incident is not changed.
- **Linking:** when an incident opens, `DeployLinkExtensions.FindSuspectedDeployIdAsync` picks the latest deploy of the monitor's repository in the 30 minutes before `StartedAt`. The down email shows it as "Likely cause".
- **Plan:** `PlanLimitSettings.AllowsGitHub` (checked on connect). `PlanLimits:EnforceGitHubIntegration` is false in Development.

## Status pages (built, step 12)
- **Managing:** `/api/workspaces/{id}/status-pages`: list and `GET {pageId}/preview` (any member), create / `PUT {pageId}` (replaces every field, monitors in display order) / delete (Owner or Admin). Monitors must belong to the workspace (404). Plan limit `MaxStatusPages` (409). The slug is unique across all workspaces (409): 3-60 of `a-z0-9` with single hyphens.
- **Public:** `GET /api/status/{slug}` (`IPublicStatusService`). Unknown and private pages are both 404. **Visitors must never get** URLs, request settings, error messages (they can name internal hosts), deploys or ids: only add to `PublicStatusPageModel` with that in mind.
- **Status:** Down if the monitor has an ongoing incident (also when paused while down), otherwise Paused, Up or Unknown. Overall: MajorOutage (something down, nothing up), PartialOutage, Operational (something up) or Unknown; paused monitors don't count.
- **Numbers:** 90 UTC days from `IDailyStatsService`, percentages rounded down. Incidents: ongoing ones plus those of the last 30 days, at most 20.
- **Cache:** 15 s in memory per slug, dropped when the page is changed or deleted (on that API instance). Monitor changes show up when it expires. There is no rate limiting yet.

## Statistics and dashboard (built, step 7)
- `GET /api/workspaces/{id}/monitors/{monitorId}/stats?range=Last24Hours|Last7Days|Last30Days|Last90Days` (any member; bad range 400; foreign/unknown monitor 404). Returns `uptimePercent`, `totalChecks`, `failedChecks`, `averageResponseTimeMs`, `maxResponseTimeMs`, `p95ResponseTimeMs`, `incidentCount`, `downtimeSeconds`, `responseTimes` (chart points) and `dailyUptime` (the strip).
  - `Last24Hours` = the last 24 whole hours (hourly points). The other ranges are whole **UTC days** ending with today: 7d = today + 6 days before (a point per 6 hours), 30d and 90d (a point per day). 24h and 7d come from the raw checks; 30d and 90d from the daily numbers.
  - `p95ResponseTimeMs` needs every response time, so it is only filled for 24h and 7d (null for 30d/90d). Averages and maximums are over the successful checks only.
  - `dailyUptime` is always one entry per UTC day ending today: the last 30 days (90 for `Last90Days`), whatever the range. A day without checks has `uptimePercent: null`.
  - `incidentCount` / `downtimeSeconds`: incidents that overlap the range, and how long they kept the monitor down inside it (an ongoing one counts up to now).
- `GET /api/workspaces/{id}/dashboard` (any member): monitor counts (`up`/`down`/`pending`/`paused`, every monitor once; paused = not active), `uptime24h`/`uptime30d` (the average of the monitors that have data, so every monitor counts the same and one without checks isn't 0%), `averageResponseTimeMs24h` (over all successful checks), `ongoingIncidentCount`, `incidentsLast30Days`, the 5 newest `ongoingIncidents`, and `monitorList` (a row per monitor with its own `uptime24h`, `uptime30d`, `averageResponseTimeMs24h`, `hasOngoingIncident`).
- `IDailyStatsService` is what both services read per-day numbers from: a finished day comes from `MonitorDailyStats`, a day that isn't rolled up yet comes from the raw checks (grouped by `("CheckedAt" AT TIME ZONE 'UTC')::date`), and a rolled-up day always wins. For speed it reads raw checks only after a monitor's latest rolled-up day, which is correct because the maintenance job rolls up every finished day.
- The statistics queries are raw SQL (`Database.SqlQuery<T>`, rows in `Utilities/StatsRows.cs`) with explicit `AT TIME ZONE 'UTC'`, so they don't depend on the database session's time zone.
- `MaintenanceWorker` (`Maintenance` settings: `Enabled`, `StartupDelaySeconds` 30, `RunIntervalMinutes` 60, `RecentDays` 2, `CatchUpDays` 100, `DeleteBatchSize` 5000) runs `IMaintenanceService`: first `RollUpDailyStatsAsync` (one set-based upsert of the finished days into `MonitorDailyStats`; today is never rolled up), then `DeleteExpiredChecksAsync` (raw checks older than the workspace plan's `CheckRetentionDays`, in batches). The first run after a start, and the first run of each new UTC day, goes back `CatchUpDays` (minimum 90, the longest retention) to fill gaps; the other runs re-roll the last `RecentDays`. Both steps are safe to repeat and to run on several API instances at once.
- **Retention safety:** a raw check is only deleted when its day already has a `MonitorDailyStats` row, and the rollup upsert never replaces a day with a smaller count (the retention cutoff can fall in the middle of a day, so a re-roll would otherwise overwrite a complete day with what is left).
- `MonitorDailyStats.AvgResponseTimeMs` / `MaxResponseTimeMs` are 0 on a day without a successful check (the columns aren't nullable); the reader treats `UpChecks = 0` as "no response time".
- Not done: `MonitorDailyStats` rows are kept forever (about one row per monitor per day); pruning old ones isn't built.

## Live updates (built, step 9)
- `Hubs/LiveHub` (`/hubs/live`, `[Authorize]`, no methods) is server-to-client only. `ILiveUpdateService.MonitorChangedAsync` sends `monitorChanged` with a `MonitorChangedModel` (`workspaceId`, `monitorId`, `statusChanged`, `incidentsChanged`). Call it **after** the change is saved; it never throws.
- Senders: `MonitorWorker` after every check, and `MonitorService` after create, update, pause, resume and delete.
- **No SignalR groups:** each send reads the workspace's current members and uses `Clients.Users(...)` (`SubClaimUserIdProvider` maps a connection to the `sub` claim), so a removed member stops receiving at once, even on an open connection.
- The message carries no monitor data: the app reloads through the normal API, so role rules (hidden headers/body) still apply.
- Auth: the token comes in the `access_token` query string, accepted only for paths under `/hubs`. Don't turn on request logging that records query strings. `CloseOnAuthenticationExpiration` closes a connection when its token expires and the client reconnects with a fresh one.
- **One API instance:** a message only reaches browsers connected to the instance that sent it. Running several needs a backplane (e.g. Redis); until then the app's once-a-minute polling covers the gap.

## Email alerts (built, step 10)
- **Alert list:** `AlertChannel` rows of type `Email` (Discord/Webhook not built). `/api/workspaces/{id}/alert-channels` (Owner or Admin): list, add, `PUT {id}` `{ isActive }`, delete. Normalized, unique per workspace, at most 10 (any address is allowed, so the cap limits misuse).
- **Kept in step with people** (`Utilities/AlertEmailExtensions`): a new workspace lists its owner (the `AddEmailAlerts` migration did the same for older ones); removing a member, leaving or deleting an account removes that address; changing an account email moves it.
- **Outbox:** `RecordAsync` adds one `AlertLog` per active channel with `NextAttemptAt = now`, saved with the incident (`Utilities/AlertQueueExtensions`). "Recovered" rows are only made for channels whose "down" was sent or is still waiting. Unique (IncidentId, AlertChannelId, Event).
- **Sending:** `Workers/AlertWorker` calls `IAlertDeliveryService.SendNextAsync`: claim with `FOR UPDATE SKIP LOCKED` and a 120 s lease, send, record `Success`/`Error`/`SentAt`. Failures retry with doubling delays up to `AlertWorker:MaxAttempts`. A "recovered" waits while its "down" is pending. Delivery is at least once (a crash right after sending can repeat an email).
- The email leaves out the URL's query string. Its link is `/incidents/{id}?workspace={id}` so the app opens the right workspace.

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
- Step 6 done: incidents (see Incidents). Tested end to end against real Postgres with a controllable local target: open after 2 failures, `StartedAt` = first failed check, no duplicates while Down, resolve on recovery, a second outage, Unknown -> Down, pause/delete behavior, filters, paging, tenant isolation (404s) and auth.
- Step 7 done: statistics and dashboard API, plus the maintenance job (see Statistics and dashboard). Tested end to end against real Postgres: 40 days of seeded history compared with independent SQL for every range (uptime, average, maximum, p95), the rollup and the retention delete (including a day split by the retention cutoff, a day beyond the catch-up window that must never be deleted, and newest days not rolled up yet), idempotent re-runs, incident downtime, dashboard counts and rows, an empty workspace, tenant isolation (404s), bad range (400) and auth (401).
- Step 8 done: the React Incidents page is connected (list with filters and paging, detail page, sidebar badge, incidents on the monitor page and dashboard); see `pingboard-frontend/CLAUDE.md`. Tested in headless Chrome against the real API and database (desktop, phone and dark mode, no console errors).
- Step 9 done: SignalR live updates (see Live updates; the client side is in `pingboard-frontend/CLAUDE.md`). Tested end to end against a throwaway Postgres database with a SignalR client (auth, tenant isolation, removed member, every trigger) and in headless Chrome with two tabs (updates in under a second, token expiry, server restart, phone width).
- Step 10 done: email alerts (see Email alerts). Tested end to end against a throwaway Postgres database and a local fake SMTP server (the migration backfill, roles, down/recovered, retries, ordering, giving up, restart, slow mail, member changes) and in headless Chrome.
- Step 11 done: GitHub webhook, deploys and incident linking (see GitHub deploys). Tested end to end against a throwaway Postgres database with signed, simulated webhooks and in headless Chrome. Not yet tried with a real GitHub repository (needs a tunnel).
- Step 12 done: public status pages (see Status pages). No migration was needed. Tested end to end against a throwaway Postgres database (65 API checks) and in headless Chrome (desktop, phone, dark mode).
- Next: plans and Stripe billing (13).

## Working preferences
- Keep responses direct and to the point.
- Explain briefly when introducing a new concept, since I'm learning.
- Work one build-order step at a time; build and confirm it compiles before moving on.

## Discord and webhook alerts (built, step 13)
- `AlertChannel.Type` is `Email`, `Webhook` or `Discord`; `Target` is the address or URL. The same `AlertLog` queue, retries and `AlertWorker` deliver all three; `AlertDeliveryService` picks the sender by type.
- `POST /api/workspaces/{id}/alert-channels` takes `{ type, target }` (type defaults to Email). Discord URLs must be `https://discord.com|discordapp.com/api/webhooks/...`; webhook URLs must be https (http in Development) and pass `MonitorInputValidator.ValidateUrl` (no internal addresses outside Development). Max 10 channels per workspace.
- Responses never return the URL (it holds a secret): `target` is `host/…` for Webhook and Discord.
- `POST .../alert-channels/{channelId}/test` sends a test message (Webhook/Discord only).
- `AlertWebhookSenderService` posts the JSON with the same DNS-rebinding guard as the monitor checker (resolve, refuse internal IPs, connect to that IP), no redirects, 10 s timeout. Discord messages disable mentions. Webhook JSON: `event` (`monitor.down` / `monitor.recovered`), `workspace`, `monitor {name,url}`, `error`, `startedAt`, `resolvedAt`, `incidentUrl`, `likelyCause`. Query strings of monitor URLs are removed.
- No migration was needed.

## Billing (built, step 14)
- Stripe is called over plain HTTP (`StripeApiService`, no SDK). Settings `Stripe`: `SecretKey`, `WebhookSecret` (only in user-secrets / `Stripe__*` env vars), `ProPriceId`, `BusinessPriceId` (price ids of the recurring monthly prices). While `SecretKey` is empty billing is off: `GET .../billing` says `isConfigured: false` and checkout/portal answer 400. No migration: the Workspace columns and `Plan.StripePriceId` already existed (the price ids come from settings).
- `GET /api/workspaces/{id}/billing` (Owner/Admin): plans, current plan, subscription status, period end. `POST .../billing/checkout {planId}` and `POST .../billing/portal` (Owner only) return `{ url }` of a Stripe page. Checkout is refused (409) while a subscription is Active/Trialing/PastDue: changes go through the portal.
- `POST /api/webhooks/stripe` (anonymous): `StripeSignature` checks `Stripe-Signature` (HMAC-SHA256 of `t.body`, 5 minute tolerance, constant-time) before the body is read; events are deduplicated in `ProcessedWebhookEvents` (Provider Stripe). Handled: `checkout.session.completed` (links customer and subscription via `client_reference_id`), `customer.subscription.created|updated|deleted` (plan from the price id, status, period end). Active, Trialing and PastDue keep the paid plan; Canceled puts the workspace back on Free. The subscription is matched through `metadata.workspace_id` (set at checkout), then subscription id, then customer id. Events for a subscription that is not the workspace's current one are ignored.
- Downgrading does not delete anything: limits are only checked when something is created.
- Local testing: `stripe listen --forward-to http://localhost:5052/api/webhooks/stripe` gives the `whsec_` secret.

## Platform admin (built, step 15)
- This is the owner of the whole application, not the workspace Owner/Admin roles. `User.IsPlatformAdmin` is set **only in the database** (no API sets it): `UPDATE "Users" SET "IsPlatformAdmin" = true WHERE "Email" = '...';`. `UserResponseModel.IsPlatformAdmin` only tells the web app to show the Admin area.
- Everything is under `/api/admin/...` with `[Authorize(Policy = "PlatformAdmin")]`. `PlatformAdminHandler` checks the database on every request (admin and not suspended), not a token claim, so removing the flag works immediately. Others get 403.
- Endpoints: `GET overview`, `GET users?search&limit&offset`, `POST users/{id}/suspend|unsuspend`, `GET workspaces?search&limit&offset`, `PUT workspaces/{id}/plan {planId, reason}`, `GET plans`, `GET audit-log`, `GET health`.
- **Suspend** means: `User.IsSuspended = true`, all refresh tokens revoked, login and refresh answer 403 "This account has been suspended." Access tokens already issued keep working until they expire (15 minutes). Platform admins and yourself can't be suspended. No impersonation.
- Plan override is refused (409) for workspaces with a Stripe subscription (their plan follows Stripe). Plan limits and prices are not editable in the UI; change the seed with a migration.
- Every change writes an `AuditLog` row (`user.suspended`, `user.unsuspended`, `workspace.plan_changed`) in the same save. `AuditLog.WorkspaceId` is now nullable (user actions belong to no workspace). Migration `AddPlatformAdmin` also adds the two `Users` columns and an index on `AuditLogs.CreatedAt`.
- Health shows database reachability, last check, overdue monitors (next check more than 2 minutes late), pending and failed alerts, and whether SMTP and Stripe are configured.
- Frontend: `/admin` (overview), `/admin/users|workspaces|plans|health|audit`, behind `AdminRoute`; a sidebar link appears for platform admins.

## Admin console (built, step 17)
- The admin area is its own shell in the web app (`components/admin/admin-shell.tsx`): own sidebar, no workspace switcher or customer pages, lazy-loaded so customers never download it. Routes `/admin`, `/admin/users|workspaces|incidents|plans|health|audit`, behind `AdminRoute` (super admins only).
- `GET /api/admin/overview` now also returns `signupsByDay` / `incidentsByDay` (30 days, zero days filled), `checksByDay` (14 days, from `MonitorDailyStats`), `recentUsers`, `recentIncidents`, `suspendedUsers`, `activeUsersLast7Days` (people with a refresh token created in 7 days) and `incidentsLast24Hours`. `AdminUserModel.LastActiveAt` is the newest refresh token of the user.
- `GET /api/admin/incidents?status=All|Ongoing|Resolved&limit&offset`: incidents of every workspace with monitor, workspace, error and times.

## Admin two-factor (removed)
- Step 16 added an authenticator-app second sign-in and an admin-only token audience. It was removed again: super admins just sign in normally. The `AddAdminTotp` migration stays in history and `RemoveAdminTotp` drops its columns.

## Admin tables (built, step 18)
- Every admin list (`users`, `workspaces`, `incidents`, `audit-log`) takes the same query: `search`, `sort`, `dir` (`asc`/`desc`), `filter`, `limit` (1-100) and `offset` (`AdminListQueryModel`). Sorting is done in the database because the lists are paged; an unknown sort key falls back to the default order, a bad incident filter is a 400. Search is case-insensitive `ILIKE` with the wildcard characters escaped.
- Sort keys: users `name|email|status|workspaces|lastActive|joined` (filters `active|suspended|admins`; people who never signed in always sort last), workspaces `name|owner|plan|members|monitors|created` (filter = a plan id; search also matches the owner's email), incidents `monitor|workspace|status|started|duration|error` (filter `Ongoing|Resolved`; search matches monitor, address, workspace and error), audit `when|admin|action` (search matches action, entity and admin email). Every list ends with `Id` as a tie-break so pages never repeat or skip a row.

## Admin polish (built, step 21)
- `GET /api/admin/users/{id}` gives the account, its workspaces and the last 10 admin actions on it. `POST users/{id}/make-admin` and `remove-admin` change `IsPlatformAdmin` from the console (audited as `user.admin_granted` / `user.admin_revoked`): never on yourself (so an admin always remains), and only a verified, not-suspended account can be promoted.
- The frontend tables keep search, sort, filter, page and page size in the address bar (`useTableState` uses `useSearchParams`) and export everything they show to CSV (`useCsvExport`, up to 5,000 rows, leading `= + - @` neutralised against spreadsheet formulas). Plan changes use `PlanChangeDialog` instead of a browser prompt.

## Demo billing extras (built, step 22)
- Demo subscribe writes an `Invoice` (`DEMO-xxxxxxxx`, shown under "Payment history" to owners and admins: `GET .../billing/invoices`). Stripe keeps its own invoices, so only demo billing writes this table.
- Free trial (demo only): `POST .../billing/demo/trial` puts a Free workspace on Pro for 14 days (`SubscriptionStatus.Trialing`, `Workspace.TrialEndsAt`). `TrialEndsAt` stays set afterwards, so a workspace gets one trial. `MaintenanceWorker` calls `ExpireTrialsAsync` every run (hourly) and moves run-out trials back to Free (audit `billing.trial_ended`); a trial that was converted to a subscription is left alone. Cancelling during a trial goes back to Free at once.

## Slack, quiet hours, maintenance (built, step 23)
- `AlertChannelType.Slack`: target must be `https://hooks.slack.com/services/...` (masked like the other URLs); payload is one coloured attachment, with `& < >` escaped so user text can't mention or link (`AlertPayloadBuilder.BuildSlackJson`).
- Quiet hours (`Workspace.QuietHoursStartMinute/EndMinute/UtcOffsetMinutes`, `GET/PUT .../alert-channels/quiet-hours`): `QuietHours.NextAllowed` sets `AlertLog.NextAttemptAt` to the end of the window when an alert is queued inside it. At delivery time a Down alert whose incident already resolved is skipped ("Not sent: the incident had already resolved"), and a Recovered alert is only sent if its Down alert was delivered.
- Maintenance windows (`MaintenanceWindow`, `api/workspaces/{id}/maintenance-windows`, Members read, Admins manage; max 7 days long, a year ahead, 50 open): in `MonitorCheckService.RecordAsync` a FAILING check inside a window that covers the workspace (MonitorId null) or the monitor is not stored, doesn't count as a failure and opens no incident. Passing checks are normal. So planned downtime doesn't hurt the uptime figures.
- Several API instances (Docker, Visual Studio) all run the monitor worker against the same database. When testing worker behaviour, make sure none of them runs old code.

## Keyword and SSL checks (built, step 24)
- `UptimeMonitor.ExpectedKeyword`: after the status matches, the first 1 MB of the body must contain the text (case-insensitive) or the check fails with `CheckErrorType.KeywordMissing`. Not allowed with HEAD.
- `UptimeMonitor.SslExpiryWarnDays` (https only, 1-90): `MonitorCheckerService` probes the certificate over its own SSRF-checked connection at most every 6 hours, stores `SslExpiresAt` / `SslCheckedAt` (through `CheckOutcome`) and fails the check with `CertificateExpiring` once the expiry is inside the warning period. It is a failed check on purpose: that opens an incident and sends the alert. A probe that can't read the certificate changes nothing (a broken certificate already fails the normal request). Editing the URL or the warning period clears the stored date.
- Multi-region checks are NOT built: they need checkers running in other places, which one API server can't provide.

## Tests
`dotnet test pingboard-backend/API.Tests` runs the unit tests (signatures, SSRF rules, alert payloads, quiet hours, demo billing and trials, maintenance windows, keyword and certificate logic) against the in-memory EF provider and a local HttpListener. They don't need Docker. Postgres-specific code (the admin sort and search queries with ILIKE, `FOR UPDATE SKIP LOCKED`) is covered by the runtime checks done by hand, not by these tests.
