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
│   ├── Services/              # Business logic (+ Services/Interfaces)
│   ├── Settings/              # Options classes bound from appsettings (JwtSettings)
│   ├── Utilities/             # ServiceResult / ServiceError, helpers
│   └── Program.cs
└── DataAccess/                # Class library referenced by API
    ├── Entities/              # Entity classes
    ├── Enums/
    ├── Configurations/        # IEntityTypeConfiguration<T> classes
    ├── Migrations/
    ├── Repositories/          # Repositories (+ Repositories/Interfaces)
    └── ApplicationDbContext.cs
```

## Architecture

```
Controller  ->  Service  ->  Repository  ->  ApplicationDbContext
```

- Controllers are thin: they validate input, call a service, and return a response model.
- Services hold the business logic and never use the DbContext directly.
- Repositories add or change entities but do not save. The service calls `SaveChangesAsync` once, so related changes are saved together.
- Entities are never returned from the API; they are mapped to response models in `API/Models`.
- Expected failures (wrong password, not found, conflict) are **returned** as `ServiceResult` / `ServiceError`, not thrown. Controllers turn them into ProblemDetails responses. Only real bugs and outages throw, and they become a 500.
- Every workspace-owned query must filter by `WorkspaceId`, so a user never sees another workspace's data.
- Use `TimeProvider`, not `DateTime.UtcNow`, for the current time in services.

## API endpoints

Anonymous:

| Method | Route                | Description                                   |
| ------ | -------------------- | --------------------------------------------- |
| POST   | `/api/auth/register` | Create an account and sign in (201)           |
| POST   | `/api/auth/login`    | Sign in with email and password               |
| POST   | `/api/auth/refresh`  | Exchange a refresh token for new tokens       |
| POST   | `/api/auth/logout`   | Revoke a refresh token (204)                  |

Everything else needs `Authorization: Bearer <accessToken>`:

| Method | Route                     | Description                                                     |
| ------ | ------------------------- | --------------------------------------------------------------- |
| GET    | `/api/users`              | You and the people who share a workspace with you               |
| GET    | `/api/users/{id}`         | Yourself or a workspace teammate, otherwise 404                 |
| GET    | `/api/users/me`           | The signed-in user                                              |
| PUT    | `/api/users/me`           | Update name and email (a new email is marked unverified)        |
| PUT    | `/api/users/me/password`  | Change password (revokes all refresh tokens), 204               |
| DELETE | `/api/users/me`           | Delete the account; 409 while you are the only owner of a workspace |

Try them in Swagger UI (`/swagger`): log in, click **Authorize**, and paste the `accessToken` without the word "Bearer".

Not built yet: email verification, password reset, workspaces, monitors, incidents, alerts, GitHub webhooks, status pages, billing.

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

## Planned monitor behavior

The background worker (not built yet) will pick active monitors whose `NextCheckAt` has passed, send the HTTP request, and record a `CheckResult`. A monitor goes **Down** after 2 consecutive failed checks, which opens an incident, links the latest deploy from the 30 minutes before it, and sends alerts. See [`CLAUDE.md`](CLAUDE.md) for the details and build order.
