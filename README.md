# PingBoard

Uptime monitoring with **deploy-aware incidents**.

PingBoard checks your websites and APIs on a schedule. When one goes down it opens an incident, sends alerts, and links the incident to the GitHub deploy that most likely caused it, for example _"API went down 3 minutes after commit a1b2c3d by Angel: 'update auth middleware'"_.

It is a multi-tenant SaaS: users sign up, create a workspace (their company), and everything they add lives inside that workspace.

> This is a portfolio project. The backend is built step by step; see [Project status](#project-status) for what works today.

## Tech stack

| Part     | Stack                                                                                       |
| -------- | ------------------------------------------------------------------------------------------- |
| Backend  | ASP.NET Core Web API (.NET 10), EF Core, PostgreSQL (Npgsql), JWT auth                      |
| Frontend | React 19, Vite, TypeScript, Tailwind CSS v4, shadcn/ui, React Router, TanStack Query, Axios, Recharts |
| Database | PostgreSQL 17 in Docker                                                                     |
| Live     | SignalR (the server pushes monitor changes to the browser)                                  |
| Billing  | Stripe subscriptions (test mode)                                           |

## Repository layout

```
pingboard/
├── docker-compose.yml     # PostgreSQL (+ optional API container)
├── pingboard-backend/     # ASP.NET Core API       -> see pingboard-backend/README.md
└── pingboard-frontend/    # React app              -> see pingboard-frontend/README.md
```

## Project status

| Area                                                        | Status                                  |
| ----------------------------------------------------------- | --------------------------------------- |
| Database model and initial migration (all entities)         | Done                                    |
| Auth: register, login, refresh, logout (JWT + refresh tokens) | Done                                  |
| Users: profile, change password, delete account             | Done                                    |
| Frontend: homepage, login, register, dashboard, account, dark mode | Done, connected to the API       |
| Frontend: Incidents (list, detail, filters, sidebar badge)  | Done, connected to the API              |
| Public status pages: chosen monitors, current status, 90-day uptime and recent incidents, shared by link | Done, connected to the API |
| Workspaces and membership check (create, list, rename, delete; frontend switcher and settings) | Done, connected to the API |
| Invitations by email (SMTP) and team management (members, roles, remove, leave) | Done, connected to the API |
| Monitors: add, edit, pause/resume, delete, plan limits (frontend and API) | Done, connected to the API |
| Monitor worker: checks every active monitor, records results, Up/Down after 2 failures; live status, response time and detail page | Done, connected to the API |
| Statistics and dashboard: uptime over 24 h / 7 d / 30 d / 90 d, response-time charts, daily uptime strip, workspace overview; daily rollup and retention job | Done, connected to the API |
| Incidents: opened when a monitor goes Down, resolved on recovery; list and detail API | Done, connected to the API |
| Live updates (SignalR): dashboard, monitors and incidents change without a reload | Done, connected to the API |
| Email alerts when a monitor goes down and recovers, with a manageable alert list | Done, connected to the API |
| GitHub deploys: signed webhooks, deploy list, and incidents linked to the deploy that went out just before | Done, connected to the API |
| Discord and webhook alerts (SSRF-guarded, with a Test button) | Done, connected to the API            |
| Billing (Stripe Checkout + portal, webhook keeps the plan in sync) | Done, needs Stripe test keys     |
| Platform admin back-office: overview, users (suspend), workspaces (plan override), plans, system health, audit log | Done, connected to the API |
| Admin tables: server-side sorting, search, filters, page sizes, CSV export, state kept in the URL; user detail page and super admin grant/revoke | Done, connected to the API |
| Demo billing (fake test checkout), invoices and a 14-day Pro trial, for when Stripe is not available | Done, connected to the API |
| Slack alerts, quiet hours and maintenance windows | Done, connected to the API |
| Monitor text check (keyword) and SSL certificate expiry warning | Done, connected to the API |
| Backend unit tests (`dotnet test pingboard-backend/API.Tests`) | Done, 85 tests |

## Quick start

You need the **.NET 10 SDK**, **Node.js** (v24 was used), **Docker**, and the EF Core CLI (`dotnet tool install --global dotnet-ef`).

**1. Start PostgreSQL** (from the repo root)

```bash
docker compose up -d postgres
```

It listens on host port **5433** (database and user `pingboard`), so it won't clash with a local PostgreSQL on 5432.

**2. Create the database tables** (from `pingboard-backend/`). The API does not apply migrations on startup.

```bash
dotnet ef database update -p DataAccess -s API
```

The API also needs an encryption key for webhook secrets in `API/appsettings.Development.json` (not in git). Make one with `openssl rand -base64 32`:

```json
"Encryption": { "Key": "<32 random bytes, Base64>" }
```

**3. Run the API** (from `pingboard-backend/`)

```bash
dotnet run --project API
```

The API is at `http://localhost:5052`, and Swagger UI at `http://localhost:5052/swagger` (Development only).

**4. Run the frontend** (from `pingboard-frontend/`)

```bash
npm install
npm run dev
```

### Demo billing (no Stripe needed)

Set `"Billing": { "DemoMode": true }` (Docker turns it on by default through `Billing__DemoMode`) and the Billing page gets a fake TEST checkout: nothing is charged, no payment provider is used, and the plan really changes. The owner can switch plans or cancel back to Free. Demo mode switches itself off as soon as Stripe keys are set, so a real server can't hand out paid plans for free.

### Billing with Stripe

Paid plans (Pro and Business) are bought through Stripe Checkout. Billing stays switched off, and the Billing page says so, until the API has Stripe keys. In Stripe's **test mode**:

1. Create two recurring monthly prices (Pro and Business) and copy their ids (`price_...`).
2. Run `stripe listen --forward-to http://localhost:5052/api/webhooks/stripe` (Stripe CLI). It prints a signing secret (`whsec_...`).
3. Give the API the keys with user-secrets (never put them in a file in the repo):

```bash
cd pingboard-backend/API
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
dotnet user-secrets set "Stripe:ProPriceId" "price_..."
dotnet user-secrets set "Stripe:BusinessPriceId" "price_..."
```

With Docker, set them as `Stripe__SecretKey`, `Stripe__WebhookSecret`, `Stripe__ProPriceId` and `Stripe__BusinessPriceId` environment variables on the `api` service instead. Restart the API, and the Upgrade buttons on the Billing page turn on. Use the test card `4242 4242 4242 4242`.

### Receiving real GitHub webhooks locally

GitHub can't reach `localhost`, so give the API a public address with a tunnel, for example `cloudflared tunnel --url http://localhost:5052`. Run the API with the `http` profile (the `https` one redirects the tunnel's requests, which GitHub doesn't follow), set `"GitHub": { "PublicApiUrl": "https://<your-tunnel>" }` in `appsettings.Development.json`, restart, and copy the webhook address and secret from the Deploys page into the repository's webhook settings.

Open the URL Vite prints (normally `http://localhost:5173`). The dev server proxies `/api` to the API on port 5052, so no extra setup is needed.

### Running everything in Docker

```bash
docker compose up -d --build
```

This starts PostgreSQL and the API (`http://localhost:5052`). Run the migration command from step 2 once against the running database. If you want to run the API from Visual Studio instead, stop the container first (`docker compose stop api`), because both use port 5052.

## Documentation

- [`pingboard-backend/README.md`](pingboard-backend/README.md): architecture, API endpoints, configuration, commands.
- [`pingboard-frontend/README.md`](pingboard-frontend/README.md): structure, routes, conventions, commands.
- `CLAUDE.md` files in each folder hold the detailed design notes and rules used while building the project.
