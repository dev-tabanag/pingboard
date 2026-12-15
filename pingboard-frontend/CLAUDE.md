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

## Styling and design system
- Tailwind utility classes directly in TSX. Prefer semantic tokens (`bg-background`, `text-muted-foreground`, `border-border`, `bg-card`, `text-primary`) over raw colors.
- Global tokens, status colors, fonts, and base styles live in `src/index.css`. Add a reusable token there before scattering a new color.
- Responsive layout: works on narrow mobile screens and on desktop dashboards. Use 16px form text (`text-base`) and generous touch targets (`h-11`/`h-12`).
- Use a bottom Drawer for record details or short workflows on mobile rather than a desktop-style modal by default.
- Quiet visual style: white cards, subtle borders/shadows, rounded surfaces, strong color only for monitor status or destructive feedback.
- Status colors are semantic tokens (e.g. `bg-up`, `bg-down`, `bg-unknown`) reused through the status mapping.
- Reuse shadcn `Button`, `Input`, `Label`, `Drawer`, etc. before creating equivalents. Do not edit primitives to fit one page; use their props and `className`.

## Routing and API
- Routes are declared in `src/App.tsx`, in three groups: public (`/`), `GuestRoute` (`/login`, `/register`; signed-in users are sent to `/dashboard`), and `ProtectedRoute` > `AppLayout` (`/dashboard`, `/account`; signed-out users are sent to `/login`).
- `AppLayout` (`src/components/app-layout.tsx`) is the shell for signed-in pages: a fixed left sidebar on desktop, a slide-in drawer menu on mobile (`lg` breakpoint), and a slim top bar with the avatar menu. The sidebar links live in `src/components/sidebar-nav.tsx`. To add an app page: create `src/pages/XPage.tsx`, add its route inside the `AppLayout` group, and add it to `MAIN_LINKS` in `sidebar-nav.tsx`.
- **Feature pages (preview):** `/monitors`, `/monitors/:id`, `/incidents`, `/deploys`, `/status-pages`, `/team` run on sample data from `src/data/sample-data.ts` (types in `src/types/`) and show `<PreviewBanner />`. Nothing is saved. When the backend endpoint exists: add the call in `src/services/`, a TanStack Query hook in `src/hooks/`, swap the sample import in the page, and remove the banner. `MonitorDetailPage` is lazy-loaded so the charting library stays out of the main bundle.
- **Dark mode:** `ThemeProvider` (`src/components/theme-provider.tsx`) stores `light | dark | system` in `localStorage` key `pingboard.theme` and toggles the `dark` class on `<html>`; an inline script in `index.html` applies it before first paint. Use semantic tokens (`bg-card`, `text-muted-foreground`, `bg-up`, ...) and charts use `var(--...)` colors so both themes work. Never hardcode light-only colors. The toggle is `ThemeMenu`, placed in both headers.
- `UserMenu` (`src/components/user-menu.tsx`) is the avatar dropdown, used in both the public and app headers.
- `useAuth()` gives `user`, `signIn`, `updateUser`, `signOut(notice?)`. `signOut('message')` shows that message on the login page.
- API base URL comes from `VITE_API_URL`. Never hardcode API origins or secrets.
- Auth: access token (1 hour) + refresh token (7 days, single use). Protected routes redirect to login.

## Change discipline
- Match nearby file formatting and import style.
- Keep scope focused. Do not replace placeholders or planned routes unless the task includes that work.
- Before handing off UI work, check the narrow mobile layout, keyboard/form behavior where relevant, and lint/build status.
