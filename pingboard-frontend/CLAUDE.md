# PingBoard Frontend

Web app (not a PWA) for the PingBoard uptime monitoring platform. The backend and overall project context are in `../pingboard-backend/CLAUDE.md`.

## Tech stack
React + Vite + TypeScript, Tailwind CSS, shadcn/ui, React Router, TanStack Query, Axios, Recharts, SignalR client, lucide-react.

No PWA: no `vite-plugin-pwa`, manifest, or service worker.

## Commands
Run from `pingboard-frontend/`:
```
npm run dev       # Vite dev server (proxies /api to the API at http://localhost:5052)
npm run lint      # oxlint
npm run build     # Type-check and production build
npm run preview   # Preview the production build
```
Run `npm run lint` for focused UI changes and `npm run build` when changing routes, types, or configuration.

## Source layout
- `src/main.tsx` boots React and imports global CSS.
- `src/App.tsx` owns the route table. Add application routes here.
- `src/pages/` one route-level screen per file; auth screens live in `src/pages/auth/`.
- `src/components/` small shared application components (Logo, StatusChip, ...).
- `src/components/landing/` homepage sections (hero, features, pricing, FAQ, ...). `src/pages/home.tsx` only composes them.
- `src/components/ui/` generated/adapted shadcn primitives. Reuse them; avoid unrelated refactors here.
- `src/hooks/` reusable stateful behavior: TanStack Query hooks per resource, SignalR hook, browser integrations.
- `src/services/` API access: the shared Axios instance (JWT interceptor, refresh-on-401) and one API module per resource. Never call the API from page components.
- `src/types/` TypeScript types mirroring the backend response models, plus display mappings and formatting helpers.
- `src/lib/` cross-cutting utilities. Import alias `@/` maps to `src/`.

## Component and state patterns
- **Pages** (`src/pages/`): file names are PascalCase and end in `Page` (`HomePage.tsx`, `auth/LoginPage.tsx`). Each page is an arrow-function component (`const LoginPage = () => { ... }`) with `export default LoginPage` at the bottom, a `<main>` root, and `{/* Section */}` comments marking each block (Header, Form, Submit, ...).
- **Forms in pages:** native inputs with `name`, `required`, `autoComplete`, `maxLength`/`minLength` matching the backend limits. Read values with `FormData` in `handleSubmit` (`React.SubmitEvent<HTMLFormElement>`); keep controlled state only where needed (e.g. password for the show/hide toggle). State: `error`, `isSubmitting`. Call the service function and chain `.then(...)` / `.catch((caught) => setError(getErrorMessage(caught)))` / `.finally(() => setIsSubmitting(false))`. Show one `role="alert"` error banner.
- Other components: function components, named local helpers for small page-only pieces.
- Route-specific state stays in its page with React hooks. Extract a hook only when behavior is reused or is a browser/library integration.
- Server state goes through TanStack Query (via hooks in `src/hooks/`), not `useEffect` + `useState`.
- Keep domain types close to the API boundary. Use `import type` for type-only imports.
- Keep display rules centralized: monitor status (`Unknown`/`Up`/`Down`) labels and Tailwind classes live in one mapping file in `src/types/`, rendered by the shared `StatusChip` in `src/components/`.
- Use `Link` from react-router for internal navigation. Add the route before linking to it.
- Accessible native controls: `button` for actions, `type="button"` for non-submit controls, labels for icon-only controls.

## Confirmations
- Anything that deletes data, removes access, changes someone's permissions, or ends sessions asks first with the shared `ConfirmDialog` (`src/components/confirm-dialog.tsx`, built on `src/components/ui/alert-dialog.tsx`). Never use `window.confirm` or an inline "are you sure?" button swap.
- Drive it with `useConfirmTarget<T>()` (`src/hooks/use-confirm-target.ts`): `ask(item)` opens it, `close()` closes it after the request succeeds, `setError(msg)` shows a failure inside the dialog. Render it only once `target` exists: `{dialog.target && <ConfirmDialog open={dialog.open} onOpenChange={dialog.onOpenChange} ... />}`. The page owns the request and passes `isPending`; the dialog can't be closed while it runs.
- Props: `title`, `description` (say what happens and, if true, that it can't be undone), `confirmLabel`, `variant` (`destructive` for deleting/removing), `error`, and `requireText` for the most dangerous actions (the person must type the workspace name or their email before the button enables).
- On phones the dialog is a bottom sheet with stacked buttons; from `sm` up it is a centered card. Cancel gets focus first (or the typed-confirm input).
- Currently confirmed: delete workspace (type its name), delete account (type your email), change password (ends all sessions), remove member (says they're emailed), change a member's role, leave workspace, revoke invitation. Not confirmed on purpose: sending or resending an invitation, renaming, logging out.

## Styling and design system
- Tailwind utility classes directly in TSX. Prefer semantic tokens (`bg-background`, `text-muted-foreground`, `border-border`, `bg-card`, `text-primary`) over raw colors.
- Global tokens, status colors, fonts, and base styles live in `src/index.css`. Add a reusable token there before scattering a new color.
- Responsive layout: works on narrow mobile screens and on desktop dashboards. Use 16px form text (`text-base`) and generous touch targets (`h-11`/`h-12`).
- Use a bottom Drawer for record details or short workflows on mobile rather than a desktop-style modal by default.
- Quiet visual style: white cards, subtle borders/shadows, rounded surfaces, strong color only for monitor status or destructive feedback.
- Status colors are semantic tokens (e.g. `bg-up`, `bg-down`, `bg-unknown`) reused through the status mapping.
- Reuse shadcn `Button`, `Input`, `Label`, `Drawer`, etc. before creating equivalents. Do not edit primitives to fit one page; use their props and `className`.

## Routing and API
- Routes are declared in `src/App.tsx`, in three groups: public (`/`), `GuestRoute` (`/login`, `/register`; signed-in users are sent to `/dashboard`), and `ProtectedRoute` (signed-out users are sent to `/login`). Inside `ProtectedRoute`: `/workspaces/new` (standalone page), then `AppLayout` with `/account`, and a nested `RequireWorkspace` group holding every page that shows workspace data (`/dashboard`, `/monitors`, ..., `/team`, `/workspace`). `RequireWorkspace` sends a user with no workspace to `/workspaces/new`.
- **Workspaces:** `WorkspaceProvider` (`src/components/workspace-provider.tsx`, inside `AuthProvider`) loads the user's workspaces with TanStack Query (`src/hooks/use-workspaces.ts`) and tracks the active one in `localStorage` key `pingboard.workspace`. `useWorkspace()` gives `workspaces`, `activeWorkspace` (with the user's `role`), `setActiveWorkspaceId`. `WorkspaceSwitcher` (top of the sidebar) switches or creates a workspace. Workspace-owned API calls will need `activeWorkspace.id`.
- `AppLayout` (`src/components/app-layout.tsx`) is the shell for signed-in pages: a fixed left sidebar on desktop, a slide-in drawer menu on mobile (`lg` breakpoint), and a slim top bar with the avatar menu. The sidebar links live in `src/components/sidebar-nav.tsx`. To add an app page: create `src/pages/XPage.tsx`, add its route inside the `AppLayout` group, and add it to `MAIN_LINKS` in `sidebar-nav.tsx`.
- **Team and invitations (connected):** `/team` lists members and pending invitations (`src/hooks/use-team.ts`), sends invitations (the API emails the link; if the email fails the page shows the link to copy), changes roles, removes members and lets non-owners leave. `/invite?token=...` (`InvitePage`, public route) is where the email link lands: it looks the invitation up, sends signed-out people to register/login with `?invite=<token>&email=<email>` (`lib/invite.ts`, `GuestRoute` and the auth pages send them back to the invitation afterwards), and signed-in people with the matching email accept it. Owners/Admins see invite controls and pending invitations; Members only see the list.
- **Monitors (connected):** `/monitors` lists, adds, edits, pauses/resumes and deletes real monitors (`src/hooks/use-monitors.ts`, `src/services/monitors.ts`, form in `src/components/monitor-form.tsx` inside a Drawer). Owners/Admins see the controls; Members only read. The add button disables at the plan's `maxMonitors` and the interval choices start at `minIntervalSeconds` (both come on the workspace). API types are `WorkspaceMonitor` / `MonitorRequestModel` in `types/monitor.ts` (PascalCase enums like `Get`, `Up`). Each monitor links to `/monitors/:id` (`MonitorDetailPage` picks `components/live-monitor-detail.tsx`, which has a range control (24 hours / 7 days / 30 days / 90 days, `useMonitorStatsQuery`) for the uptime, average response (and p95), incidents and downtime numbers and the response chart, a daily uptime strip (`components/daily-uptime-strip.tsx`) and the newest checks). The interval choices include 10 s but only appear when the workspace's `minIntervalSeconds` allows it (Development).
- **Dashboard (connected):** `/dashboard` shows the workspace overview from `GET .../dashboard` (`src/hooks/use-dashboard.ts`, `src/services/dashboard.ts`, `components/dashboard-overview.tsx`): monitors up, ongoing incidents, 24 h uptime (30 d in the hint), average response, the ongoing incidents (each links to its monitor) and a row per monitor. It only appears once the workspace has a monitor; the getting-started checklist stays below it, and its "Add your first monitor" step ticks off by itself. Monitor mutations also invalidate the dashboard query. Types for the statistics and dashboard are in `src/types/stats.ts` and `src/types/dashboard.ts` (they mirror the backend models; enum values like `Last7Days` and `Up` are PascalCase strings).
- **Incidents (connected):** `/incidents` lists the workspace's incidents from `GET .../incidents` (`src/hooks/use-incidents.ts`, `src/services/incidents.ts`): filters All / Ongoing (with the workspace's ongoing count) / Resolved, `?monitor=<id>` limits it to one monitor (a chip clears it; a value that isn't a GUID is ignored), 25 per page with "Show more". `/incidents/:id` (`IncidentDetailPage`) shows the start, end, duration and error, the likely cause and the checks recorded during the incident (`components/check-row.tsx`, shared with the monitor page). The sidebar shows the ongoing count on "Incidents" (`useOngoingIncidentCountQuery`). The monitor page has an Incidents section (latest 5, "View all" opens the list filtered to it) and the dashboard's ongoing incidents link to their detail page. A suspected deploy (`LikelyCause`, `DeploySummary`) appears when the API sends one; otherwise the list hides the box and the detail page says why there is none. Incident queries don't retry 4xx answers, so "Incident not found" shows at once. Types are `WorkspaceIncident`, `IncidentList` and `IncidentDetail` in `types/incident.ts`.
- **Live updates (connected):** `LiveUpdatesProvider` (`components/live-updates-provider.tsx`, wraps `AppLayout` in `App.tsx`) holds one SignalR connection (`services/live.ts`, message type in `types/live.ts`) and turns each `monitorChanged` message into query invalidations, batched (250 ms for a real change, 2 s for a routine check; routine checks don't reload statistics). It only invalidates keys shaped `['monitors' | 'dashboard' | 'incidents', workspaceId, ...]`, so keep that shape. Queries the server can change use `useRefreshInterval()` (`hooks/use-live-updates.ts`): every 10 s without the connection, every 60 s with it. `LiveIndicator` in the top bar shows the state.
- **Token refresh:** refresh tokens are single use, so refreshing is serialized across tabs with `navigator.locks` (`services/api.ts`). Anything outside the Axios instance that needs a token uses `getFreshAccessToken()`; never call `/api/auth/refresh` elsewhere.
- **Alerts (connected):** `/alerts` (`AlertsPage`, `hooks/use-alerts.ts`, `services/alerts.ts`, `types/alert.ts`) manages who is emailed; Owners/Admins only (the sidebar link has `managersOnly`). `RequireWorkspace` handles `?workspace=<id>` on links from alert emails: it switches to that workspace, then drops the parameter.
- **Deploys (connected):** `/deploys` (`DeploysPage`, `hooks/use-deploys.ts`, `services/deploys.ts`, `types/deploy.ts`) lists repositories and deploys, refetched every 10 s (deploys are not sent over SignalR). Owners/Admins connect a repository and open its settings drawer (`components/repository-settings.tsx`, `components/webhook-setup.tsx`): webhook address, secret (only right after it is made), linked monitors, branch, disconnect. `workspace.gitHubIntegration` says whether the plan allows connecting.
- **Status pages (connected):** `/status-pages` (`StatusPagesPage`, `hooks/use-status-pages.ts`, `services/status-pages.ts`, `types/status-page.ts`): Owners/Admins create pages and edit them (`components/status-page-settings.tsx`: title, address, public switch, ordered monitors with optional names); everyone sees the preview. Making a public page private or changing its address asks first. `/status/:slug` (`PublicStatusPage`) is a route outside every guard with no app navigation; it calls the API with plain axios (no token) and refreshes every 30 s. Both draw the page with `components/status-page-view.tsx`. `workspace.maxStatusPages` disables the create button.
- `MonitorDetailPage` is lazy-loaded so the charting library stays out of the main bundle.
- **Dark mode:** `ThemeProvider` (`src/components/theme-provider.tsx`) stores `light | dark | system` in `localStorage` key `pingboard.theme` and toggles the `dark` class on `<html>`; an inline script in `index.html` applies it before first paint. Use semantic tokens (`bg-card`, `text-muted-foreground`, `bg-up`, ...) and charts use `var(--...)` colors so both themes work. Never hardcode light-only colors. The toggle is `ThemeMenu`, placed in both headers.
- `UserMenu` (`src/components/user-menu.tsx`) is the avatar dropdown, used in both the public and app headers.
- `useAuth()` gives `user`, `signIn`, `updateUser`, `signOut(notice?)`. `signOut('message')` shows that message on the login page.
- API base URL comes from `VITE_API_URL`. Never hardcode API origins or secrets.
- Auth: access token (1 hour) + refresh token (7 days, single use). Protected routes redirect to login.

## Change discipline
- Match nearby file formatting and import style.
- Keep scope focused. Do not replace placeholders or planned routes unless the task includes that work.
- Before handing off UI work, check the narrow mobile layout, keyboard/form behavior where relevant, and lint/build status.
