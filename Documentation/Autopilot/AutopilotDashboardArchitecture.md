# NØVA Development Autopilot Management Dashboard

## Architecture Overview

The web frontend is a Single Page Application (SPA) that provides a browser-based interface for managing the NØVA Development Autopilot workflow. It communicates with the backend `.NET 10` services via a REST API and real-time updates via SignalR.

### Technology Stack

| Layer | Technology | Rationale |
|-------|-----------|-----------|
| UI Framework | **React 18** + TypeScript | Industry-standard, fully typed, strong ecosystem; compatible with the project's existing .NET/WinUI stack |
| Build Tool | **Vite 6** | Fast HMR, lean production builds, ES module native support |
| Styling | **Tailwind CSS 3** | Utility-first, consistent theming (light/dark), no custom CSS overhead |
| Real-time | **ASP.NET Core SignalR** (client: `EventSource`/polyfill stub) | Server-push updates for agent status, workflow progression, and Git events; fallback polling for compatibility |
| Data fetching | **TanStack React Query v5** | Server-state synchronization, caching, background refetching, automatic retries |
| Routing | **React Router v7** | Declarative routing, `<Routes>` tree, `NavLink` active state |
| HTTP Client | **Axios** | Interceptor support for auth tokens, error normalization |
| Icons | **Lucide React** | Lightweight, consistent icon set, tree-shakable |
| Notifications | **React Hot Toast** | Simple API, themed alerts, dismiss-by-timeout |
| Global UI state | **Zustand** (persisted `localStorage`) | UI preferences only (theme, sidebar); server state stays in React Query |
| Tests | **Vitest 4** + jsdom + React Testing Library | Fast ESM-native tests, same config as Vite |

All choices respect the existing .NET 10 / Windows App SDK stack and the project's MVVM/Convention-over-configuration philosophy.

**Status (2026-12-23):** the `web/` project exists and is verified — typecheck, lint, 6 tests, and a production build all pass. The `.NET` API and `AutopilotHub` endpoints referenced below are not yet implemented in the repository.

### Directory Structure (Web)

```
web/
├── src/
│   ├── api/                # Hand-written fetch/axios clients per resource
│   │   ├── client.ts       # Axios instance, base URL, auth + error-normalizing interceptors
│   │   ├── projects.ts     # listProjects/getProject/createProject/deleteProject
│   │   ├── agents.ts       # listAgents/getAgentStatus
│   │   ├── workflows.ts    # listWorkflows/startWorkflow/stopWorkflow/cancelWorkflow/streamWorkflowLogs
│   │   ├── git.ts          # listRepositories/pullRepository/commitRepository
│   │   └── config.ts       # listProfiles/createProfile/getLocalizationString
│   ├── components/         # Reusable UI components
│   │   ├── layout/         # App shell, navigation, theming (Layout.tsx)
│   │   └── StatusBadge.tsx # Colored status badge
│   ├── hooks/              # Custom React hooks (useSignalR, EventSourcePolyfill, signalr)
│   ├── pages/              # Page-level components (mapped via Router)
│   │   ├── DashboardPage.tsx
│   │   ├── ProjectsPage.tsx
│   │   ├── AgentsPage.tsx
│   │   ├── WorkflowPage.tsx
│   │   ├── GitPage.tsx
│   │   └── ConfigPage.tsx
│   ├── stores/             # Zustand/persist for UI preferences only (settings.ts)
│   ├── test/               # Vitest setup (jest-dom matchers)
│   ├── types/              # Shared TypeScript types/interfaces (api.ts)
│   ├── utils/              # Utility functions (formatters, validators)
│   ├── App.tsx             # Root component with route tree
│   ├── main.tsx            # Entry point (QueryClient, BrowserRouter, Toaster)
│   ├── index.css           # Tailwind directives, dark-mode color-scheme
│   └── vite-env.d.ts       # ImportMetaEnv typing for VITE_API_* vars
├── index.html
├── tsconfig.json           # App + node project references (tsc -b)
├── tsconfig.app.json       # src strict build project
├── tsconfig.node.json      # vite/vitest config project
├── vite.config.ts          # Vite config with API/SignalR proxy
├── vitest.config.ts        # jsdom environment, test setup
├── tailwind.config.js
├── postcss.config.js
├── eslint.config.js        # Flat config, typescript-eslint
└── package.json
```

### API Communication

The frontend connects to the existing `.NET 10` backend services through a dedicated API layer.

#### REST API Endpoints (ASP.NET Core Minimal APIs)

| Area | Endpoints | Purpose |
|------|-----------|---------|
| `Projects` | `GET /api/projects` – list all<br>`POST /api/projects` – create<br>`GET /api/projects/{id}` – detail<br>`PUT /api/projects/{id}` – update<br>`DELETE /api/projects/{id}` – delete | Full CRUD for build projects |
| `Agents` | `GET /api/agents` – list<br>`GET /api/agents/{id}/status` – real-time status | Agent monitoring |
| `Workflows` | `GET /api/workflows` – list<br>`POST /api/workflows/start` – start<br>`POST /api/workflows/{id}/stop` – stop<br>`POST /api/workflows/{id}/cancel` – cancel<br>`POST /api/workflows/{id}/logs` – fetch log entries | Workflow execution control |
| `Git` | `GET /api/git/repos` – discovered repos<br>`POST /api/git/pull` – pull<br>`POST /api/git/commit` – commit | Git integration |
| `Config` | `GET /api/config/profiles` – list profiles<br>`POST /api/config/profiles` – create<br>`GET /api/localization?key=…&culture=…` – localization lookup | Configuration panels |

All responses use the backend DTOs mirrored in `src/types/api.ts` (`ProjectSummary`, `AgentStatus`, `WorkflowProgress`, `GitRepoSummary`, `GitEventPayload`, `ProfileSummary`, `LocalizedString`). The .NET side has not yet been written to serve these shapes, so endpoint availability is an open issue.

#### SignalR Hub (`Hubs/AutopilotHub.cs`)

The hub broadcasts real-time updates:

| Method | Payload | Consumers |
|--------|---------|-----------|
| `AgentsUpdated` | `AgentStatus[]` | Agent monitoring panel |
| `WorkflowProgress` | `WorkflowProgress` (`workflowId`, `progress`, `status`, `log`) | Workflow execution panel |
| `ProjectChanged` | `ProjectSummary` | Project list refresh |
| `GitEvent` | `GitEventPayload` (`type`, `repoPath`, `message`, `timestamp`) | Git integration view |

The hub uses JSON serialization matching the backend `JsonSerializer`. The client-side `src/types/api.ts` declares `SignalRParsedEvent` for these envelopes; no hub exists in the repository yet, so the client is an unverified contract.

#### SignalR client (`src/hooks/`)

- `signalr.ts` resolves `EventSource` to `window.EventSource` or the polyfill, and exposes `connect(url)`.
- `useSignalR({ url, onMessage })` opens one connection per `url`, parses each `message` event as JSON, routes errors to `console.error`, and closes on unmount. It exposes `connected` and `reconnectAttempts` (currently `0`; reconnection is left to `EventSource`'s native behavior).
- `EventSourcePolyfill.ts` is a minimal fallback used when `window.EventSource` is missing, with a static `dispatch(url, type, data)` and listener cleanup on `close()` (fixed so `close()` removes all per-type listeners, not just the URL key).
- Neither is wired to a page yet: the hub does not exist, and pages use polling (`agents` 15 s, `workflows` 5 s) as the live path.

#### API Client (`src/api/`)

Hand-written TypeScript clients (not OpenAPI-generated yet) over an Axios instance:

- The base URL is `import.meta.env.VITE_API_BASE_URL ?? ''`; an unset value makes requests relative, so the Vite proxy handles them in dev. In production the API must share the origin or the variable must be set.
- Authorization bearer token from `localStorage` key `nova_auth_token`, attached by a request interceptor.
- Response errors normalized into `ApiError` (`code`, `message`, `details?`) by a response interceptor; network failures become `{ code: 'NETWORK_ERROR', message: 'Unable to reach the API server.' }`.
- Retry is handled by React Query (`retry: 2`, `staleTime: 30s`, `refetchOnWindowFocus: false` in `main.tsx`).
- Cancellation support is passed through Axios signal or React Query cancellation for long-running operations (workflow log streaming).

### Component Architecture

#### Layout

- **Sidebar** (collapsible, width 16rem/4rem) with `NavLink` navigation to: Dashboard, Projects, Agents, Workflow, Git, Configuration. Collapsible state comes from the persisted Zustand store.
- **Main content area** rendering the matched route via `<Outlet />`.
- No separate topbar in the current implementation; theme toggle and user menu are not yet built.

#### Key Components

| Component | Responsibility |
|-----------|---------------|
| `Layout` | Sidebar + `<Outlet />`; collapsible nav, `NavLink` active styling |
| `StatusBadge` | Colored badge with `success`/`warning`/`danger`/`neutral` tones and optional `title` |
| `DashboardPage` | Stat cards (projects, active agents, running workflows, API status) plus agent and recent-workflow lists |
| `AgentsPage` | Agent cards with status tone, progress bar (`data-testid="agent-progress-<id>"`), current task; 15 s polling |
| `ProjectsPage` | Create-project form, list with status badge, delete button; mutations invalidate `['projects']` |
| `WorkflowPage` | Start/cancel controls, progress bars, log stream section (`streamWorkflowLogs`, keeps last 200 lines) |
| `GitPage` | Repository list with clean/dirty badge and pull action; commit form (repo path + message, empty file list) |
| `ConfigPage` | Profile list/create form, localization preview (key + culture selector, queried only when a key is entered) |

All components are **functional**, typed with TypeScript. Server state comes from React Query; local form state uses `useState`; UI preferences use Zustand. The `CommunityToolkit.Mvvm` reference applies to the .NET side only — the web client has no ViewModel layer.

### State Management

| State Type | Storage | Sync Mechanism |
|------------|---------|----------------|
| Authentication token | `localStorage` key `nova_auth_token` | Sent as bearer token on every API call by the request interceptor |
| UI preferences (theme, sidebar collapsed) | Zustand `persist` → `localStorage` key `nova-settings` | Hydrated on startup; written on change |
| Project list (cached) | React Query cache (`['projects']`) | Refetch after create/delete mutations; SignalR `ProjectChanged` would invalidate (hub not yet wired) |
| Agent status (live) | React Query (`['agents']`) with `refetchInterval: 15_000` | 15 s polling as the current mechanism; SignalR push is the target |
| Workflow status (live) | React Query (`['workflows']`) with `refetchInterval: 5_000` | 5 s polling; log streaming via `streamWorkflowLogs` on demand |
| Workflow logs | React `useState` (last 200 lines) | Appended from the log-stream call, capped to avoid unbounded growth |
| Form state (create project/profile, commit, localization key) | React `useState` | Submitted via API; errors shown inline/toasts |

React Query (`useQuery`, `useMutation`) is the primary source of truth for server state. Local UI state lives in React `useState` or the lightweight Zustand store for shared UI preferences.

### Routing

| Route | Component | Notes |
|-------|-----------|------|
| `/` | redirect to `/dashboard` | `<Navigate replace />` |
| `/dashboard` | `DashboardPage` | Stat cards + agent/workflow lists |
| `/projects` | `ProjectsPage` | Create/delete/list |
| `/agents` | `AgentsPage` | Polling agent cards |
| `/workflow` | `WorkflowPage` | Start/cancel + log stream |
| `/git` | `GitPage` | Repos/pull/commit |
| `/config` | `ConfigPage` | Profiles/localization |
| `*` | redirect to `/dashboard` | `<Navigate replace />` |

The current app uses `BrowserRouter` with a nested layout route (`element={<Layout />}`) wrapping all pages. There is no auth guard or `/login` route yet: the `nova_auth_token` is read by the API interceptor when present, but unauthenticated API calls fail at the server. Auth guard and login page are still outstanding.

### Real-Time Update Strategy

1. **Connection established** – `useSignalR({ url, onMessage })` creates an `EventSource` to `/autopilotHub` (Vite proxies it with `ws: true`). The polyfill is only used when `window.EventSource` is unavailable. The hook is currently exported but not wired to any page.
2. **Automatic reconnection** – `EventSource` reconnects natively; the hook logs a warning on error and exposes `reconnectAttempts: 0` (placeholder, not yet implemented).
3. **Subscribed events** –
   - `AgentsUpdated` → would invalidate `['agents']` in React Query.
   - `WorkflowProgress` → would update the workflow list/log panel.
   - `ProjectChanged` → would invalidate `['projects']`.
   - `GitEvent` → would append to the Git activity feed.
4. **Fallback polling** – currently active by default: agents every 15 s, workflows every 5 s. SignalR, when connected, remains an additional push channel to be wired into the pages.
5. **Error boundaries** – SignalR parse/connection errors are logged via `console.error`/`console.warn`; UI errors surface as React Query error states or toasts. A React error boundary is not yet implemented.

### Git Integration UI

- **Repository Discovery** – Calls `GET /api/git/repos` on mount; lists detected NØVA OS project repos on the local machine.
- **Pull** – Per-repo button calls `POST /api/git/pull` with `{ repoPath }`; on success invalidates `['git-repos']`, on failure shows the returned output in a toast.
- **Commit** – Form with repository path and commit message; sends `POST /api/git/commit` with an empty `files` array (staged-file selection is not yet implemented).
- **Recent Activity** – No SignalR `GitEvent` feed yet; the repo list is the current view, and `GitEvent` would add a real-time activity feed.

### Configuration Panels

- **Profile Selection** – Lists profiles from `GET /api/config/profiles`; a create form posts `{ name, description }` and invalidates the list. The predefined profiles (`Gaming`, `GamingAndStreaming`, `Everyday`) are expected from the backend; selection/persistence to a chosen profile is not yet implemented.
- **Localization Preview** – Key input plus culture selector (`en-US`, `cs-CZ`, `sk-SK`); `GET /api/localization` with `key`/`culture` query params is queried only when the key is non-empty, showing the resolved value or a "Not found" badge.
- **Agent Settings** – Not implemented; agent toggles would live here and reflect in the Agent Monitoring panel.

### Build & Deploy

- **Development** – `npm run dev` (Vite) at `http://localhost:5173`, proxies `/api` and `/autopilotHub` to `http://localhost:5001` (or `VITE_API_PROXY_TARGET`) with `changeOrigin` and `secure: false`.
- **Production** – `npm run build` outputs to `dist/` (index.html + hashed assets). The current `package.json` has no backend static-hosting step; serving `dist/` from the .NET app's `wwwroot/` or a static host is still to be wired.
- **Docker** – Not yet defined. The proposed multi-stage build would use the .NET SDK/runtime image and a Node build stage, publishing static files alongside the WinUI 3 app.
- **CI/CD** – `windows-ci.yml` exists at the repo root. Frontend verification commands (`npm run typecheck`, `npm run lint`, `npm test`, `npm run build`) are documented below and have all passed locally as of 2026-12-23.

### Security Considerations

- All API endpoints require bearer token authentication (ASP.NET Core JWT). The web client attaches `Authorization: Bearer <nova_auth_token>` via an axios request interceptor; when no token is present, requests are sent without one.
- SignalR connections are authorized via the same JWT token; the hub context checks `context.User.Identity.IsAuthenticated`.
- CORS is configured to allow only the dashboard origin (e.g., `http://localhost:5173` in dev, the deployed domain in prod).
- Git operations run under the authenticated user's context; no admin bypass.
- The localization preview calls the API for a key/culture pair typed by the user; there is no client-side caching of `.resw` values, and the response is only displayed to the current user.

### Accessibility

- Tailwind CSS configurations include `dark:` variants for high-contrast mode support.
- All interactive elements have meaningful `aria-label`s or accessible text content (navigation, form fields, delete/cancel buttons include the entity name).
- Color contrast meets WCAG AA; the theme toggle respects the user's `prefers-color-scheme` media query.
- Keyboard navigation is supported throughout (Tab order, Enter to submit forms).
- Screen-reader-friendly markup: lists (`ul`/`li`), `role="status"` for loading, `role="alert"` for errors.
- A full screen-reader test suite and modal focus trapping are not yet implemented.

### Migration Path from Existing DashboardViewModel

The existing `DashboardViewModel` in the WinUI 3 backend already provides the data shapes (`HostSystemInfo`, `ProjectStatus`, `WindowsSourceInfo`, `BuildConfigInfo`). The web dashboard re-queries these via the API but does not duplicate the ViewModel. Instead:

- The API layer maps the backend models to **shared DTOs** (`ProjectSummary`, `AgentStatus`, `WorkflowProgress`) that both the WinUI ViewModel and the React components can consume.
- Localization keys used in the web app are a subset of the existing `.resw` set; new keys are added only when the web UI requires a concept not present in the desktop app (e.g., "Git commit message", "SignalR reconnection status").
- The `ViewModelLocator` already registers `DashboardViewModel` – the web dashboard is a separate codebase and does not need to integrate with the desktop ViewLocator.

---

## Open Issues / Decisions Needed

| Item | Options | Default (recommended) |
|------|---------|----------------------|
| Auth mechanism | ASP.NET Core Individual Auth / Google OAuth / Windows Auth | Individual auth with JWT, cookie-less |
| SignalR transport | WebSockets / long-polling | Auto (prefer WebSockets, fallback long-pooling); the current client is a raw `EventSource` stub with no explicit transport negotiation or backoff |
| API versioning | None / explicit version prefix (`/api/v1/`) | None for now; add if breaking changes arise |
| Test framework for frontend | Vitest + React Testing Library / Jest | **Implemented:** Vitest 4 + jsdom + React Testing Library (6 tests passing) |
| CSS framework upgrade path | Tailwind 3 → 4 when stable | **Implemented:** Tailwind 3.4 (upgrade only if the build or tree-shaking requires it) |
| SignalR client library | `@microsoft/signalr` / raw `EventSource` | Raw `EventSource` + polyfill stub; swap to `@microsoft/signalr` when the hub needs reconnection/backoff control |
| `useSignalR` wiring | Hook exported but unused by pages | Wire it when the `AutopilotHub` exists in the backend |
| API contract | OpenAPI-generated clients / hand-written | **Implemented:** hand-written clients; generate from OpenAPI once the backend exposes it |

---

## Next Steps

1. **API backend** – Implement the minimal-API endpoints and the `AutopilotHub` in the .NET projects, then point `VITE_API_BASE_URL`/proxy at them.
2. **Wire real-time into pages** – Call `useSignalR` in the relevant pages and invalidate React Query keys on `AgentsUpdated`/`WorkflowProgress`/`ProjectChanged`/`GitEvent`.
3. **Auth** – Add the login page and a route guard; the interceptor already reads `nova_auth_token`.
4. **Build core pages** – Dashboard, Project list, Agent monitoring are implemented; enrich with detail/edit views and linked agent/workflow pages.

---
*Architecture designed 2026-12-23; updated 2026-12-23 to reflect the implemented `web/` project. This document is the authoritative source for the NØVA Development Autopilot web dashboard implementation. Deviations must be recorded as design decisions with justification.*