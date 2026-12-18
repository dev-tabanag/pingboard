# PingBoard frontend

React single-page app for PingBoard. For the project overview and how to start everything, see the [root README](../README.md).

## Stack

React 19, TypeScript, Vite, Tailwind CSS v4, shadcn/ui (Base UI), React Router, TanStack Query, Axios, Recharts, lucide-react. SignalR (`@microsoft/signalr`) keeps monitor and incident data current.

## Getting started

```bash
npm install
npm run dev
```

The dev server (normally `http://localhost:5173`) proxies `/api` and `/hubs` (WebSocket) to the backend on `http://localhost:5052`, so start the API first for login and account features to work.

| Command           | What it does                   |
| ----------------- | ------------------------------ |
| `npm run dev`     | Vite dev server                |
| `npm run lint`    | Lint with oxlint               |
| `npm run build`   | Type-check and production build |
| `npm run preview` | Serve the production build     |

### Environment

`VITE_API_URL` is the API base URL. Leave it empty in development (the proxy handles it). Set it only when the API lives on a different origin, for example a deployed build. See `.env.example`.

## Pages and routes

| Route                | Page                | Access        | Data                          |
| -------------------- | ------------------- | ------------- | ----------------------------- |
| `/`                  | Homepage (landing)  | Public        | Static                        |
| `/login`, `/register`| Auth pages          | Signed out    | Backend API                   |
| `/invite`            | Accept invitation   | Public        | Backend API                   |
| `/dashboard`         | Dashboard           | Signed in     | Backend API, live             |
| `/monitors`, `/monitors/:id` | Monitors    | Signed in     | Backend API, live             |
| `/incidents`, `/incidents/:id` | Incidents | Signed in     | Backend API, live             |
| `/team`, `/workspace`| Team, workspace     | Signed in     | Backend API                   |
| `/account`           | Account settings    | Signed in     | Backend API (`/api/users/me`) |
| `/alerts`            | Alert list          | Owner, Admin  | Backend API                   |
| `/deploys`           | Deploys             | Signed in     | **Sample data**               |
| `/status-pages`      | Status pages        | Signed in     | **Sample data**               |

Pages marked sample data are previews: they use `src/data/sample-data.ts`, show a "Preview with sample data" banner, and don't save anything. To connect one when its backend endpoint exists, add the call in `src/services/`, a TanStack Query hook in `src/hooks/`, swap the sample import in the page, and remove the banner.

## Source layout

```
src/
├── main.tsx            # Boots React and the providers
├── App.tsx             # Route table (public, guest-only, signed-in)
├── pages/              # One route-level screen per file (auth screens in pages/auth/)
├── components/
│   ├── ui/             # shadcn primitives (don't edit for one page)
│   ├── landing/        # Homepage sections
│   └── ...             # App layout, sidebar, headers, shared components
├── hooks/              # use-auth, use-theme, ...
├── services/           # Axios instance (JWT + refresh-on-401), API calls, session storage
├── types/              # TypeScript types mirroring backend models
├── data/               # Temporary sample data
└── lib/                # Utilities (error messages, formatting)
```

Imports use the `@/` alias for `src/`.

## How it works

- **Auth:** access and refresh tokens are kept in `localStorage` (key `pingboard.session`) and removed on logout. The Axios instance adds the access token to requests, and on a 401 it refreshes once (refresh tokens are single use) and retries. A rejected refresh token signs the user out.
- **Route guards:** `GuestRoute` sends signed-in users to `/dashboard`; `ProtectedRoute` sends signed-out users to `/login`.
- **Layout:** signed-in pages use `AppLayout`: a sidebar on desktop, a slide-in menu on mobile, and a top bar with the theme toggle and avatar menu.
- **Dark mode:** Light, Dark or System (default), saved in `localStorage` (`pingboard.theme`) and applied before first paint to avoid a flash. Use semantic color tokens (`bg-card`, `text-muted-foreground`, `bg-up`, `bg-down`), never light-only colors.
- **Monitor status colors** are tokens in `src/index.css` and are rendered through `StatusChip`.

## Conventions

- Pages are PascalCase files ending in `Page` (`LoginPage.tsx`) and are arrow-function components with `export default` at the bottom.
- Forms use native inputs with the backend's length limits and read values with `FormData`.
- Server data should go through TanStack Query; components don't call the API directly.
- More detail is in [`CLAUDE.md`](CLAUDE.md).
