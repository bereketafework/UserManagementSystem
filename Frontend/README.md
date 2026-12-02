# User Management – Frontend

Vue 3 + TypeScript single-page app for the User Management Service (`../Backend`).

| Concern             | Library                                                                                          |
| ------------------- | ------------------------------------------------------------------------------------------------ |
| Styling             | Tailwind CSS v4 (design tokens in `src/assets/main.css`, light + dark)                           |
| UI primitives       | [Reka UI](https://reka-ui.com) headless components, styled in `src/components/ui` (shadcn-style) |
| Server state        | TanStack Query (caching, background refresh, cache invalidation after edits)                     |
| Tables              | TanStack Table (column model + persisted column visibility)                                      |
| Forms               | vee-validate + Zod (schemas mirror the backend's FluentValidation rules)                         |
| Icons / toasts      | Lucide, vue-sonner                                                                               |
| App state / routing | Pinia, Vue Router                                                                                |
| HTTP                | axios (one client, normalized `ApiError`s)                                                       |

## No tenant IDs

The frontend never sends, receives or stores a tenant ID:

- **One account, several workspaces.** An email has one global account (one
  password) and can belong to several companies. `POST tenant/public/api/v1/auth/login`
  takes `{ email, password, companyName? }`. With a company name (or when the
  account has a single workspace) it returns an access token for it; otherwise it
  returns a short-lived workspace-selection token (kept in memory only) and the
  sign-in page asks which workspace to open
  (`POST …/account/workspaces/select`). A company name the account can't use
  fails exactly like a wrong password.
- **Switch workspace without a password** from the account menu (shown when the
  account belongs to more than one company). The query cache is cleared and the
  signed-in UI re-mounts for the new company.
- Recently used workspaces are remembered on the device by name; the last one is
  preselected (and sent as `companyName`) on the next sign-in.
- **Shareable sign-in links** use the company name (`/login?company=Acme%20Corp`).
- **User details open in a side sheet** keyed by ID in memory, so user IDs are
  never in the URL. Filters, page and page size _are_ in the URL
  (`/users?status=inactive&page=2`), so filtered views can be bookmarked.

## Company branding

People with `platform.branding.manage` open **Branding** (`/company`) to set the
logo, display name, tagline, welcome message, brand colour (presets or any hex),
sidebar style, corner radius, font, density, default light/dark mode and support
links. A live preview (light and dark) updates while editing; nothing changes for
others until **Save**.

- `src/lib/theme/branding.ts` turns the settings into CSS tokens. The brand
  colour is converted to OKLCH and nudged where needed so text and icons keep
  readable contrast in both modes.
- `src/stores/branding.ts` applies the look to the whole app (tokens, favicon,
  tab title) for every user of the company after sign-in, and caches it per
  company on the device. The `index.html` pre-paint script re-applies the cache
  before the app loads, so there is no flash of the default theme. The sign-in
  page shows a remembered company's logo and colours with no public endpoint.
- People keep control: Settings → Appearance offers "Company default" (the
  admin's choice) or their own light / dark / system preference.

## Roles, permissions and products

Authorization is permission-based (`platform.users.read`, `platform.users.manage`,
`platform.roles.read`, `platform.roles.manage`, `platform.branding.manage`, plus
product permissions such as `erp.finance.read`). `session.can(permission)` and
`session.canAccessProduct(code)` read the access token's `permissions` / `products`
claims and are refreshed from `GET …/access/me` after sign-in, after a workspace switch
and on reload. Routes declare `meta.requiresPermission`; the sidebar, command palette
and actions only show what the person may use. The overview shows ERP / LMS / EMR as
accessible, "No access" (subscribed, but not in the person's roles) or "Not subscribed".

## API used

| Call                  | Endpoint                                                                                                                             |
| --------------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| Products catalog      | `GET central/public/api/v1/products`                                                                                                 |
| Register company      | `POST central/public/api/v1/tenants/register`                                                                                        |
| Sign in               | `POST tenant/public/api/v1/auth/login`                                                                                               |
| Workspaces            | `GET tenant/protected/api/v1/account/workspaces`; `POST …/account/workspaces/select` (pick or switch)                                |
| Access                | `GET tenant/protected/api/v1/access/me`; `GET …/access/permissions`                                                                  |
| Roles                 | `GET`, `POST tenant/protected/api/v1/roles`; `GET`, `PUT`, `DELETE …/roles/{id}`                                                     |
| Set / change password | `POST tenant/public/api/v1/auth/change-password`                                                                                     |
| Users                 | `GET`, `POST tenant/protected/api/v1/users`; `GET …/users/me`; `GET`, `PATCH`, `DELETE …/users/{id}`; `POST …/users/{id}/resend-otp` |
| Branding              | `GET`, `PUT`, `DELETE tenant/protected/api/v1/company/branding`; `PUT`, `DELETE …/company/branding/logo`                             |

## Features

| Area                                                            | Route                         | Who                        |
| --------------------------------------------------------------- | ----------------------------- | -------------------------- |
| Sign in (credentials → workspace picker, remembered workspaces) | `/login`                      | public                     |
| Create a workspace (2-step wizard, pick products)               | `/register`                   | public                     |
| Set password with a one-time password, then auto sign-in        | `/set-password`               | public                     |
| Overview: products, KPIs, team composition, activity            | `/`                           | signed in                  |
| Users: search, filters, pagination, column chooser, CSV export  | `/users`                      | `platform.users.read`      |
| Invite / edit roles / deactivate / remove / resend invite       | `/users` (and the ⌘K palette) | `platform.users.manage`    |
| Roles: list, create / edit with permissions per product, delete | `/roles`                      | `platform.roles.read`      |
| Branding                                                        | `/company`                    | `platform.branding.manage` |
| Settings: profile, change password, session, theme              | `/settings/:tab`              | signed in                  |

Also included:

- **Command palette** (`Ctrl K` / `⌘K` or `/`): jump to pages, search people,
  run actions.
- **Session handling:** sign-out when the token expires, sync across tabs, and
  return to the previous page after signing in again.
- **Accessibility:** keyboard navigation, focus management in dialogs, a
  skip-to-content link, ARIA labels and reduced-motion support.
- Light, dark and system themes without a flash on load.
- Responsive layout with a collapsible sidebar and a mobile drawer.

The old `/profile`, `/change-password` and `/users/:id` URLs redirect to their
new equivalents.

## Getting started

Requirements: Node.js 20.19+ and the backend running locally.

```bash
cd Frontend
npm install
npm run dev        # http://localhost:5173
```

The Vite dev server proxies `/user-management-service/*` to the backend
(default `https://localhost:9501`), so the browser never makes cross-origin
requests. To point it somewhere else, copy `.env.example` to `.env.local` and
set `VITE_API_PROXY_TARGET`.

```bash
npm run build      # type-check (vue-tsc) + production build into dist/
npm run preview    # serve the production build (same proxy)
npm run typecheck  # vue-tsc only
npm run lint       # ESLint (Vue + TypeScript), zero warnings allowed
npm run format     # Prettier (+ Tailwind class sorting)
```

For a production build served from a different origin than the API, set
`VITE_API_BASE_URL` (for example `https://api.example.com`) before building, and
allow that origin in the backend's CORS settings.

## Project structure

```
Frontend/
├── index.html                 # pre-paint theme script (no light/dark flash)
├── vite.config.ts             # @ alias, dev/preview proxy, vendor chunking
└── src/
    ├── main.ts                # Pinia, TanStack Query, router, HTTP auth hooks
    ├── App.vue                # tooltip provider + toaster
    ├── assets/main.css        # Tailwind v4 theme tokens (light/dark)
    ├── router/                # routes, auth guard, legacy redirects
    ├── lib/
    │   ├── api/               # axios client, typed services, ApiError
    │   ├── validation.ts      # Zod schemas (mirror backend rules)
    │   ├── forms.ts           # validation timing, server-error → field mapping
    │   └── query.ts, format.ts, utils.ts
    ├── stores/                # session, workspaces, ui, userActions (Pinia)
    ├── composables/           # useUsers (queries/mutations), useTheme, export…
    ├── layouts/               # AppShell (signed in), AuthLayout (split screen)
    ├── components/
    │   ├── ui/                # design-system primitives (Button, Dialog, Select…)
    │   ├── layout/            # sidebar, header, command palette, progress bar
    │   ├── users/             # badges, form dialog, details sheet, actions host
    │   └── shared/            # password input/strength, empty state, stat card…
    └── views/                 # auth/, users/, settings/, DashboardView, NotFound
```
