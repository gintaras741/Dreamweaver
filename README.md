# Dreamweaver - World Building Platform

A structured world building platform for writers, tabletop RPG players, and creators. Build and document fictional worlds through interconnected articles, typed relationships, and an interactive relationship graph.

---

## Problem Description

### System Purpose

Dreamweaver is a web-based platform that allows users to create and manage fictional worlds in a structured, consistent way. Users can write articles about the people, places, events, and organizations that make up their world, and define typed relationships between them (e.g. "ruled", "born in", "participated in"). The platform surfaces the connections between articles as an interactive graph and enforces visibility rules so that worlds can be shared publicly or kept private.

The system consists of two parts: a REST API backend and a single-page frontend application.

### Domain Objects

The system is built around three hierarchically related domain objects:

| Object | Hierarchy | Description |
|---|---|---|
| **World** | Root | Top-level object. Belongs to one member, contains many articles. |
| **Article** | World → Article | Describes a world element - a character, place, event, or organisation. Has a type and rich-text content stored as JSONB. |
| **Relationship** | Article → Relationship | A typed link between two articles (e.g. "ruled", "born in"). Belongs to the source article. |

## Technology Stack

| Layer | Technology |
|---|---|
| Frontend | React 19 + TypeScript 7, Vite 8, Tailwind CSS v4, Radix UI, Tiptap v3, React Flow |
| API Client | Orval + TanStack Query |
| Routing | React Router v8 |
| Backend | ASP.NET Core (.NET 10 LTS, controllers), FluentValidation, Serilog |
| Auth | ASP.NET Core Identity + JWT bearer tokens with rotating refresh tokens |
| ORM | Entity Framework Core 10 + Npgsql |
| Database | PostgreSQL 18 |
| API docs | OpenAPI + Scalar |
| Tooling | Docker Compose, GNU make, Bruno, oxlint, Prettier, xUnit v3 + Testcontainers |

## Running locally

Prerequisites: .NET 10 SDK, Node.js 24+, Docker Desktop, GNU make, and Git Bash (Windows).

```bash
make setup      # restore packages and tools, create .env from .env.example
make dev-db     # start PostgreSQL in Docker
make migrate    # create the tables
make dev        # the API (https://localhost:5001) and Vite (http://localhost:5173); seeds demo data on first start
make test       # backend integration tests + frontend typecheck and lint
make demo-api   # run the Bruno collection against the running API (in a second terminal)
make reset-db   # drop the database, migrate and reseed
make help       # list every target
```

API docs (Scalar) are at <https://localhost:5001/api/docs>, the raw OpenAPI spec at `/api/openapi/v1.json`
(also exported to [docs/openapi.json](docs/openapi.json) by `make openapi`).

## API

Base path `/api`. JSON with camelCase property names, enums as strings. Successful responses are
`application/json`; every error is an RFC 9457 problem details body (`application/problem+json`).

### Endpoints

| Method | Path | Description | Success |
|---|---|---|---|
| GET | `/api/worlds` | List worlds (`scope=public\|mine\|all`, `search`, `genre`, `sort=updated\|name`, paging) | 200 |
| GET | `/api/worlds/{worldId}` | World details with article / relationship counts and owner | 200 |
| POST | `/api/worlds` | Create a world | 201 |
| PUT | `/api/worlds/{worldId}` | Replace a world's editable fields | 200 |
| DELETE | `/api/worlds/{worldId}` | Delete a world and everything in it | 204 |
| GET | `/api/worlds/{worldId}/articles` | Articles of a world (`type`, `search`, `tag`, `sort=title\|updated\|startYear`, paging) | 200 |
| GET | `/api/worlds/{worldId}/articles/{articleId}` | Full article including its Tiptap content | 200 |
| POST | `/api/worlds/{worldId}/articles` | Create an article | 201 |
| PUT | `/api/worlds/{worldId}/articles/{articleId}` | Replace an article | 200 |
| DELETE | `/api/worlds/{worldId}/articles/{articleId}` | Delete an article and its relationships | 204 |
| GET | `…/articles/{articleId}/relationships` | Relationships of an article (`direction=both\|outgoing\|incoming`, paging) | 200 |
| GET | `…/articles/{articleId}/relationships/{relationshipId}` | One relationship (must involve the article) | 200 |
| POST | `…/articles/{articleId}/relationships` | Create a relationship with this article as the source | 201 |
| PUT | `…/articles/{articleId}/relationships/{relationshipId}` | Replace a relationship (through the source article) | 200 |
| DELETE | `…/articles/{articleId}/relationships/{relationshipId}` | Delete a relationship (through the source article) | 204 |
| GET | `/api/worlds/{worldId}/graph` | All articles (nodes) and relationships (edges) of a world | 200 |
| GET | `/api/me/dashboard` | The caller's dashboard (aggregated resource, see below) | 200 |
| GET | `/api/health` | Health check (database reachable) | 200 |

Auth and admin endpoints (not part of the 15 CRUD methods):

| Method | Path | Auth | Description | Success |
|---|---|---|---|---|
| POST | `/api/auth/register` | none | Create a Member account and sign in | 201 |
| POST | `/api/auth/login` | none | Sign in (or get a 2FA challenge) | 200 |
| POST | `/api/auth/refresh` | refresh cookie | New access token; rotates the refresh token | 200 |
| POST | `/api/auth/logout` | refresh cookie (+ Bearer) | Revoke the refresh token and the current access token | 204 |
| POST | `/api/auth/logout-all` | Bearer | Revoke every session of the user | 204 |
| GET | `/api/auth/me` | Bearer | The current user | 200 |
| GET | `/api/auth/2fa` | Bearer | 2FA status and recovery codes left | 200 |
| POST | `/api/auth/2fa/setup` | Bearer | New authenticator key and `otpauth://` URI (for the QR code) | 200 |
| POST | `/api/auth/2fa/enable` | Bearer | Confirm the first code, turn 2FA on, get 10 recovery codes | 200 |
| POST | `/api/auth/2fa/disable` | Bearer | Turn 2FA off (needs a code or a recovery code) | 204 |
| POST | `/api/auth/2fa/verify` | none | Second login step with the challenge token and a code | 200 |
| GET | `/api/users` | Admin | List users (`search`, paging) | 200 |
| PUT | `/api/users/{userId}/role` | Admin | Change a role (can't demote yourself) | 200 |
| DELETE | `/api/users/{userId}` | Admin | Delete a user and their worlds (can't delete yourself) | 204 |

### Status codes

| Code | When |
|---|---|
| 200 / 201 / 204 | Successful GET or PUT / POST (with a `Location` header) / DELETE |
| 400 | The request can't be read: invalid JSON, missing body, a JSON array instead of an object, a value of the wrong type (`"startYear": "500"`, `1.5`, a number larger than int32), an unknown enum value, `page=abc` |
| 401 | No valid access token for an endpoint that needs one (missing, expired, tampered, wrong signature, `alg: none`, revoked on logout); wrong login credentials |
| 403 | Signed in, but not allowed (e.g. editing someone else's world) |
| 404 | Not found, or private and not visible to the caller (existence isn't leaked); also non-GUID ids |
| 409 | Duplicate article title in a world (ignoring case) or duplicate relationship (same source, target and type), including concurrent races on the unique index |
| 422 | Readable but invalid: field rules (lengths, `EndYear < StartYear`, unsafe image URLs, content that isn't a Tiptap document), business rules (relationship to itself or to another world), out-of-range paging and unknown `sort` / `scope` / `type` / `direction` values (the message lists the allowed values) |
| 429 | Too many login / register / 2FA attempts from one IP (10 per minute) |

**400 vs 422.** MVC's DataAnnotations validation is switched off; all validation runs through FluentValidation
and returns 422 with `errors: { field: [messages] }`. Anything left in ModelState can only come from model binding
or JSON parsing, so it is turned into a 400 (`ModelBindingErrors` in `Common/FluentValidationFilter.cs`).

**Paging.** `?page=1&pageSize=20` (max 100). Out-of-range values are rejected with 422, not silently clamped, so a
client always gets what it asked for or an explanation.

### Hypermedia

Every world, article and relationship, and every paginated list, has a HAL-style `_links` object. Links depend on
the caller's permissions: `update` / `delete` (and `createArticle`, `createRelationship`) only appear when the caller
may perform them. Lists have `self`, `prev` and `next` links that keep the current filters. Links are built with
ASP.NET Core's `LinkGenerator` in one link builder per resource (`WorldLinks`, `ArticleLinks`, `RelationshipLinks`).

### Aggregated resource

`GET /api/me/dashboard` is the use case where the returned resource is built from several entities: the **user**,
their **worlds** (each with article and relationship counts and the last edit time), the five most recently edited
**articles** across those worlds (with the world name), and totals.

## Demo data

Seeding runs on startup when `Seed__Enabled=true` and the database has no users (or with `make reset-db`).
Passwords come from `.env`.

| Account | Role | Owns |
|---|---|---|
| `admin@dreamweaver.dev` | Admin | Saltglass (public, post-apocalyptic) |
| `mira@dreamweaver.dev` | Member | Valderia (public, high fantasy, 21 articles, 38 relationships), The Drowned Archive (private) |
| `tomas@dreamweaver.dev` | Member | Hollow Stars (public, sci-fi), Thornbury (private, cozy mystery) |

Seeded rows use fixed ids (`Data/Seed/SeedIds.cs`), e.g. Valderia `b0000000-0000-0000-0000-000000000001` and King
Juozas II `c0000000-0000-0000-0000-000000000001`. Valderia contains a deliberate contradiction: Juozas II dies in
500 but his "ruled" relationship runs until 501. It is the test case for the planned consistency linter.

## Authentication

### Roles

| Role | Who | Can |
|---|---|---|
| Guest | No token | Read public worlds, articles and relationships |
| Member | Every registered account | Everything a guest can, plus create worlds and manage the content of their own worlds |
| Admin | Seeded (`admin@dreamweaver.dev`) | Everything, in every world, plus user management |

Private worlds return 404 to anyone who isn't the owner or an admin. Members editing someone else's public world get 403.

### Access token

- A JWT signed with **HS256**. The key comes from `Jwt__Secret` (at least 32 bytes) and is never in git.
- Valid for **15 minutes**. Returned in the response body of register / login / refresh and sent as
  `Authorization: Bearer <token>`.
- Claims: `sub` (user id), `email`, `name` (display name), **`role`** (`Member` or `Admin`), `jti` (token id),
  `iat`, `exp`, `iss`, `aud`. Authorization checks such as `[Authorize(Roles = "Admin")]` use the role from the
  token, without a database lookup.
- Validation checks the signature, issuer, audience and lifetime, and only accepts HS256 (so `alg: none` and other
  algorithms are rejected). A token id on the logout denylist is rejected too.

### Refresh token: rotation with reuse detection

- A random 64-byte value, valid for **14 days**. Only its SHA-256 hash is stored in the `refresh_tokens` table.
- Sent as the cookie `dreamweaver_refresh`: `HttpOnly` (JavaScript can't read it), `Secure` (HTTPS only),
  `SameSite=Strict` (not sent on requests from other sites) and `Path=/api/auth` (not sent anywhere else).
- **Rotation:** every `POST /api/auth/refresh` revokes the token it received and returns a new one. All tokens from
  one login form a *family*.
- **Reuse detection:** if a refresh token that was already rotated or revoked is presented again, it must have been
  copied. The API then revokes the whole family, which signs out both the attacker and the real user. The real user
  signs in again; the attacker can't.
- **Logout invalidates both tokens:** it revokes the refresh token, and puts the access token's `jti` on a denylist
  (`revoked_access_tokens`, cached in memory) until the token would have expired. `logout-all` revokes every family
  of the user.

**Why this strategy.** The access token is short-lived and kept only in memory in the browser, so XSS can't steal
it from storage and a leaked token is useful for 15 minutes at most. The long-lived refresh token is in a cookie
that scripts can't read and other sites can't trigger. Rotation means each refresh token works only once, and
reuse detection turns a stolen token into an alarm instead of a silent long-term session. Sending the access token
in a header (not a cookie) keeps the API stateless and standard REST, so tools like Bruno and curl work without
special handling, and means the API needs no CSRF protection.

**Trade-off.** When a user is deleted or their role changes, their refresh tokens are revoked at once, but an
access token they already hold keeps working until it expires (at most 15 minutes), because access tokens are
checked without a database lookup. A logout is immediate, because it adds the token to the denylist.

### Other protections

- Passwords: at least 8 characters with a letter and a digit, hashed by ASP.NET Core Identity.
- Brute force: login, register and 2FA verify are rate-limited to 10 requests per minute per IP (429). Five wrong
  passwords or 2FA codes lock the account for 5 minutes.
- **Two-factor authentication (TOTP):** works with any authenticator app. With 2FA on, the password step returns
  only `requiresTwoFactor: true` and a 5-minute, single-use challenge token, which can't be used as an access token
  (different audience). Ten one-time recovery codes are shown once and stored as SHA-256 hashes. The seeded admin has
  2FA off so the API demo stays non-interactive.

## Frontend

React 19 single-page app in [frontend/](frontend/), served by Vite at <http://localhost:5173> in development. Vite
proxies `/api` to the API, so the browser sees one origin, the same as in production.

### Design

- Every colour, font, size, radius, shadow, duration and breakpoint is a token in
  [src/design/tokens.css](frontend/src/design/tokens.css). Components only use semantic names (`bg-surface`,
  `text-ink-muted`, `border-hairline`, `bg-accent`), and Tailwind's default palette is removed, so the whole look
  changes by editing that one file.
- The living style guide at [`/styleguide`](http://localhost:5173/styleguide) (not linked from the menus) shows every token (with contrast
  ratios computed live), the type scale, every UI component in its states, and the article-type image fallbacks.
- Responsive from 360 px. The breakpoints are 480, **768** (menu switches from a drawer to a horizontal bar) and
  1200 px.
- World pages take the world's own accent colour. It's blended with the light text colour (`.world-theme` in
  `base.css`), so any colour the owner picks becomes a readable pastel on the dark background.

### Wireframes

Low-fidelity wireframes of every screen (desktop and mobile) are in [docs/wireframes/](docs/wireframes/), as PNGs
and one [PDF](docs/wireframes/wireframes.pdf).

### Pages

| Path | Page | Who |
|---|---|---|
| `/` | Home: what Dreamweaver is, the latest public worlds | everyone |
| `/explore` | Public worlds with search, genre filter, sort and paging (kept in the URL) | everyone |
| `/login`, `/register`, `/login/2fa` | Log in, create an account, the two-step code | guests |
| `/me` | Your worlds, totals and recently edited articles (the aggregated `/api/me/dashboard`) | members |
| `/worlds/new` | Create a world | members |
| `/worlds/:id` | World home: banner, summary, facts, articles grouped by type with search and type filter | visibility rules |
| `/worlds/:id/graph` | Relationship graph (React Flow + dagre), type focus, zoom and fit; a node opens the preview | visibility rules |
| `/worlds/:id/settings` | Edit the world, delete it (the confirmation names the articles and relationships it takes along) | owner, admin |
| `/worlds/:id/articles/:id` | Article: text, years, tags, cover, connections (add / edit / delete in modals, each opens a preview) | visibility rules |
| `/worlds/:id/articles/new`, `…/edit` | Editor: Tiptap text with a toolbar, type tiles, years, tags, cover; Ctrl/Cmd+S saves; asks before leaving unsaved changes | owner, admin |
| `/admin/users` | All accounts: search, change role, delete | admin |
| `/settings/security` | Two-step login (QR code, recovery codes, turn off) and "log out everywhere" | members |
| `/styleguide` | The living style guide | everyone (not in the menus) |

Every page that loads data has a skeleton while loading, an empty state that says what to do next, and an error state.
An API 404 / 403 / 401 shows a designed "not found" / "no access" / "log in" page instead of a crash. Edit and delete
controls appear only when the resource's `_links` say the caller may use them.

The article pages (Tiptap), the graph (React Flow) and the security page (QR code) are loaded on demand, so the first
page load stays small.

### Structure

| Folder | What's in it |
|---|---|
| `src/app/` | Providers, routes, route guards, navigation config, query client |
| `src/api/` | Orval output (`generated/`, never edited), the fetch mutator `http.ts`, the in-memory `auth-store.ts`, `ApiError` |
| `src/design/` | Tokens, base styles, fonts |
| `src/components/ui/` | Primitives (Button, Field, Input, Select, Switch, RadioGroup, Dialog, Menu, Tooltip, Toast…) built on unstyled Radix |
| `src/components/layout/` | Header, mobile drawer, footer, page container, designed error states |
| `src/features/` | Feature code: `auth/`, `worlds/`, `articles/` (incl. the editor), `relationships/`, `graph/`, `admin/`, `account/`. Each has an `api.ts` with its queries and mutations |
| `src/pages/` | Route pages |
| `src/styleguide/` | The `/styleguide` page |

### Auth in the browser

- The access token lives only in memory (`auth-store.ts`). On start-up `AuthProvider` calls `/api/auth/refresh`
  with the HttpOnly cookie to restore the session, and shows a splash until it resolves.
- `http.ts` adds the `Authorization` header to every generated call. On a 401 it refreshes once (concurrent
  requests share the same refresh, because the server rotates the cookie and would treat a second use as theft) and
  retries. If the refresh fails, the user is sent to `/login?next=…`.
- Forms use react-hook-form + zod schemas that mirror the server rules. Server 422 field errors and 409 conflicts
  are shown on the matching field.
- After a change, the affected queries are refreshed by path prefix (`src/lib/invalidate.ts`). Creating and deleting
  a relationship is optimistic: the list updates at once and rolls back if the server refuses.

## API demo (Bruno)

The [bruno/](bruno/) folder is a [Bruno](https://www.usebruno.com/) collection (plain-text `.bru` files, one per
request) with `local` and `prod` environments. Open the folder in the Bruno app to click through it, or run
`make demo-api` to run it with the Bruno CLI against `https://localhost:5001`. It signs in as Mira, Tomas and the
admin, then runs every CRUD method, the hierarchical lists, and the 400 / 401 / 403 / 404 / 409 / 422 cases
(including a tampered token and editing someone else's world). It finishes with the logout flow: refresh (new
tokens) → logout (204) → the old access token gets 401 → the old refresh cookie gets 401. It creates its own world
and deletes it at the end, so it can be run repeatedly. A run takes about 5 seconds.
