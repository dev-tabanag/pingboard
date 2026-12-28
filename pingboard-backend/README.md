# PingBoard backend

ASP.NET Core Web API (.NET 10) with EF Core and PostgreSQL. For the full project overview and quick start see the [root README](../README.md).

## Structure

```
pingboard-backend/
├── pingboard-backend.slnx
├── Dockerfile                 # Builds the API image (build context = this folder)
├── API/                       # Startup project
│   ├── Controllers/           # Thin controllers
│   ├── Models/                # Request and response models
│   ├── Services/              # Business logic and queries (+ Services/Interfaces)
│   ├── Settings/              # Options classes bound from appsettings (JwtSettings)
│   ├── Utilities/             # ServiceResult / ServiceError, helpers
│   └── Program.cs
└── DataAccess/                # Class library referenced by API
    ├── Entities/              # Entity classes
    ├── Enums/
    ├── Configurations/        # IEntityTypeConfiguration<T> classes
    ├── Migrations/
    └── ApplicationDbContext.cs
```

## Architecture

```
Controller  ->  Service  ->  ApplicationDbContext
```

- Controllers are thin: they validate input, call a service, and return a response model.
- Services hold the business logic and query `ApplicationDbContext` directly. They call `SaveChangesAsync` once, so related changes are saved together.
- `DataAccess` only defines the database: entities, enums, configurations, migrations and the DbContext. No queries or logic live there.
- Entities are never returned from the API; they are mapped to response models in `API/Models`.
- Expected failures (wrong password, not found, conflict) are **returned** as `ServiceResult` / `ServiceError`, not thrown. Controllers turn them into ProblemDetails responses. Only real bugs and outages throw, and they become a 500.
- Every workspace-owned query must filter by `WorkspaceId`, so a user never sees another workspace's data.
- Use `TimeProvider`, not `DateTime.UtcNow`, for the current time in services.

## API endpoints

Anonymous:

| Method | Route                | Description                                   |
| ------ | -------------------- | --------------------------------------------- |
| POST   | `/api/invitations/lookup` | Who invited you, to which workspace and role, for the accept page |
| POST   | `/api/auth/register` | Create an account and sign in (201)           |
| POST   | `/api/auth/login`    | Sign in with email and password               |
| POST   | `/api/auth/refresh`  | Exchange a refresh token for new tokens       |
| POST   | `/api/auth/logout`   | Revoke a refresh token (204)                  |

| POST   | `/api/webhooks/github/{repositoryId}` | Called by GitHub. Proven by `X-Hub-Signature-256`, not by a login |
| GET    | `/api/status/{slug}` | A public status page: monitor status, 90-day uptime, recent incidents. No login; cached for 15 seconds |

Everything else needs `Authorization: Bearer <accessToken>`:

| Method | Route                     | Description                                                     |
| ------ | ------------------------- | --------------------------------------------------------------- |
| GET    | `/api/users`              | You and the people who share a workspace with you               |
| GET    | `/api/users/{id}`         | Yourself or a workspace teammate, otherwise 404                 |
| GET    | `/api/users/me`           | The signed-in user                                              |
| PUT    | `/api/users/me`           | Update name and email (a new email is marked unverified)        |
| PUT    | `/api/users/me/password`  | Change password (revokes all refresh tokens), 204               |
| DELETE | `/api/users/me`           | Delete the account; 409 while you are the only owner of a workspace |
| GET    | `/api/workspaces`         | The workspaces you belong to, with your role                    |
| POST   | `/api/workspaces`         | Create a workspace on the Free plan; you become its Owner (201) |
| GET    | `/api/workspaces/{id}`    | One of your workspaces; 404 if you are not a member             |
| PUT    | `/api/workspaces/{id}`    | Rename (Owner or Admin; a Member gets 403)                      |
| DELETE | `/api/workspaces/{id}`    | Delete the workspace and everything in it (Owner only), 204     |
| GET    | `/api/workspaces/{id}/members` | Members and their roles (any member)                       |
| PUT    | `/api/workspaces/{id}/members/{userId}` | Change a role to Admin or Member (Owner only)      |
| DELETE | `/api/workspaces/{id}/members/{userId}` | Remove a member, or leave if it is you (204). The owner cannot be removed |
| GET    | `/api/workspaces/{id}/invitations` | Pending invitations (Owner or Admin)                   |
| POST   | `/api/workspaces/{id}/invitations` | Invite by email and send the link (201). Owners invite Admins or Members, Admins only Members. Re-inviting an email replaces the old invitation. 409 when the plan's member limit is reached |
| DELETE | `/api/workspaces/{id}/invitations/{invitationId}` | Cancel an invitation (204)               |
| GET    | `/api/workspaces/{id}/monitors` | Monitors (any member; Members don't see request headers or bodies) |
| POST   | `/api/workspaces/{id}/monitors` | Create a monitor (Owner or Admin, 201). 400 for bad or internal URLs, 409 at the plan's monitor limit or below its minimum interval |
| GET    | `/api/workspaces/{id}/monitors/{monitorId}` | One monitor                                  |
| PUT    | `/api/workspaces/{id}/monitors/{monitorId}` | Replace a monitor's settings (Owner or Admin) |
| DELETE | `/api/workspaces/{id}/monitors/{monitorId}` | Delete it with its history (Owner or Admin), 204 |
| GET    | `/api/workspaces/{id}/monitors/{monitorId}/checks` | 24 h uptime and average response, hourly averages, and the newest checks (any member) |
| POST   | `/api/workspaces/{id}/monitors/{monitorId}/pause` and `/resume` | Stop or restart checks (Owner or Admin) |
| GET    | `/api/workspaces/{id}/repositories` | Connected GitHub repositories (any member; only Owners and Admins get the webhook address) |
| POST   | `/api/workspaces/{id}/repositories` | Connect one (Owner or Admin, 201). Returns the webhook secret, shown only this once. 409 if the plan has no GitHub integration |
| PUT    | `/api/workspaces/{id}/repositories/{repositoryId}` | Set the tracked branch and the linked monitors |
| POST   | `/api/workspaces/{id}/repositories/{repositoryId}/secret` | Replace the webhook secret |
| DELETE | `/api/workspaces/{id}/repositories/{repositoryId}` | Disconnect it and delete its deploys, 204 |
| GET    | `/api/workspaces/{id}/deploys` | The newest deploys (`?limit=`, at most 100) |
| POST   | `/api/invitations/accept` | Join a workspace with the token from the link. Must be signed in with the invited email |

Try them in Swagger UI (`/swagger`): log in, click **Authorize**, and paste the `accessToken` without the word "Bearer".

**Status pages** (`/api/workspaces/{id}/status-pages`)

| Method | Route | Description |
|--------|-------|-------------|
| GET    | `/status-pages` | The workspace's status pages (any member) |
| POST   | `/status-pages` | Create one (Owner or Admin, 201). 409 at the plan's page limit or if the address is taken |
| PUT    | `/status-pages/{pageId}` | Replace title, address, visibility and the ordered monitor list (Owner or Admin) |
| DELETE | `/status-pages/{pageId}` | Delete it (Owner or Admin) |
| GET    | `/status-pages/{pageId}/preview` | What visitors would see, also while private (any member) |

Not built yet: email verification, password reset, Discord and webhook alerts, billing.

## Authentication

- **Access token:** JWT (HMAC-SHA256), valid for 1 hour, with claims `sub` (user ID), `email`, `name` and `jti`.
- **Refresh token:** 64 random bytes, valid for 7 days, single use. Only its SHA-256 hash is stored. `/refresh` revokes the old token and issues a new one; presenting an already-used token revokes all of that user's tokens (possible theft).
- Changing the password revokes all refresh tokens.
- Passwords use ASP.NET Core `PasswordHasher<User>` (PBKDF2). Emails are stored trimmed and lower case.

## Configuration

| Setting                                | Notes                                                                                   |
| -------------------------------------- | --------------------------------------------------------------------------------------- |
| `ConnectionStrings:DefaultConnection`  | PostgreSQL connection. Set in `appsettings.Development.json` locally; in Docker or production use the `ConnectionStrings__DefaultConnection` environment variable. |
| `Jwt:Issuer`, `Jwt:Audience`           | Set in `appsettings.json`.                                                              |
| `Jwt:AccessTokenMinutes`, `Jwt:RefreshTokenDays` | Default 60 and 7.                                                             |
| `Smtp:Host`, `Smtp:Port`, `Smtp:FromName` | Set in `appsettings.json` (Gmail: `smtp.gmail.com`, 587, STARTTLS).                  |
| `Smtp:Username`, `Smtp:Password`       | **Secret.** Locally use `dotnet user-secrets set "Smtp:Username" ...` / `"Smtp:Password"` from `API/` (for Gmail the password is an App Password). In production set `Smtp__Username` and `Smtp__Password`. Without them the API runs, but invitation emails are not sent and the app shows the link to copy instead. |
| `MonitorWorker:Enabled`, `PollIntervalSeconds`, `MaxConcurrentChecks`, `RetryDelaySeconds` | The background worker that checks monitors. Defaults: on, 2, 20, 30. |
| `PlanLimits:EnforceMemberLimit`, `EnforceMinInterval` | Default true. `appsettings.Development.json` turns `EnforceMinInterval` off so intervals can be 10 s while developing. |
| `PlanLimits:EnforceGitHubIntegration`  | Default true. Set false locally to use GitHub deploys on the Free plan. |
| `Encryption:Key`                       | **Secret.** 32 random bytes, Base64; encrypts webhook secrets. Set in `appsettings.Development.json` locally and `Encryption__Key` in production. The app fails at startup without it. If it changes, every repository needs a new secret. |
| `GitHub:PublicApiUrl`                  | The address GitHub reaches the API at (a tunnel or your domain), used in the webhook address shown to users. Empty = the address of the request. |
| `Frontend:BaseUrl`                     | Address of the web app, used for links in emails. Default `http://localhost:5173`; set `Frontend__BaseUrl` in production. |
| `Jwt:SecretKey`                        | At least 32 characters. The development key is in `appsettings.Development.json`. **In production set `Jwt__SecretKey`.** The app fails at startup if it is missing. |

Never commit production secrets.

## Commands

Run from `pingboard-backend/`:

```bash
dotnet run --project API                              # run the API (http://localhost:5052)
dotnet ef migrations add <Name> -p DataAccess -s API  # add a migration
dotnet ef database update -p DataAccess -s API        # apply migrations
```

The API does not apply migrations on startup. Run the update command against the running PostgreSQL after pulling new migrations.

## Database

PostgreSQL 17, started from `docker-compose.yml` at the repo root (`docker compose up -d postgres`, host port 5433).

- Enums are stored as strings.
- Entities are configured in `IEntityTypeConfiguration<T>` classes under `DataAccess/Configurations`.
- Three plans (Free, Pro, Business) are seeded with placeholder limits and prices.
- The full entity list, indexes and delete behavior are described in [`CLAUDE.md`](CLAUDE.md).

## Live updates

`/hubs/live` is a SignalR hub. After every check, and when a monitor is added, edited, paused, resumed or deleted, the API sends `monitorChanged` (`workspaceId`, `monitorId`, `statusChanged`, `incidentsChanged`) to the workspace's current members. The message carries no monitor data; the client reloads it through the normal API. The hub needs the access token, sent as `access_token` in the query string for WebSockets, and closes the connection when the token expires.

## Email alerts

Each workspace has an alert list, managed by its Owner and Admins at `/api/workspaces/{id}/alert-channels` (list, add, turn on/off, remove; at most 10 addresses). The owner is on it from the start, and removing a member removes their address. When an incident opens or resolves, the emails are queued in the database with it and sent by a background worker (`AlertWorker` settings), which retries failures. They need the `Smtp` settings below.

## Monitor behavior

The background worker runs inside the API: it picks active monitors whose `NextCheckAt` has passed, sends the HTTP request, and records a `CheckResult`. A monitor goes **Down** after 2 consecutive failed checks (the second check comes sooner than a full interval). Going Down opens an incident, and recovering resolves it. Both send email alerts. Linking the latest deploy from the 30 minutes before it is not built yet. See [`CLAUDE.md`](CLAUDE.md) for the details and build order.
