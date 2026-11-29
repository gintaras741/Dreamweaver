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

### Status codes

| Code | When |
|---|---|
| 200 / 201 / 204 | Successful GET or PUT / POST (with a `Location` header) / DELETE |
| 400 | The request can't be read: invalid JSON, missing body, a JSON array instead of an object, a value of the wrong type (`"startYear": "500"`, `1.5`, a number larger than int32), an unknown enum value, `page=abc` |
| 401 | The action needs a signed-in user |
| 403 | Signed in, but not allowed (e.g. editing someone else's world) |
| 404 | Not found, or private and not visible to the caller (existence isn't leaked); also non-GUID ids |
| 409 | Duplicate article title in a world (ignoring case) or duplicate relationship (same source, target and type), including concurrent races on the unique index |
| 422 | Readable but invalid: field rules (lengths, `EndYear < StartYear`, unsafe image URLs, content that isn't a Tiptap document), business rules (relationship to itself or to another world), out-of-range paging and unknown `sort` / `scope` / `type` / `direction` values (the message lists the allowed values) |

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

Until authentication is added, every request runs as one seeded user chosen with `DevelopmentUser__As`
(`Mira` by default; `Tomas`, `Admin` or `Guest`).

## API demo (Bruno)

The [bruno/](bruno/) folder is a [Bruno](https://www.usebruno.com/) collection (plain-text `.bru` files, one per
request) with `local` and `prod` environments. Open the folder in the Bruno app to click through it, or run
`make demo-api` to run it with the Bruno CLI against `https://localhost:5001`: every CRUD method, the hierarchical lists, and the 400 / 403 / 404 /
409 / 422 cases. It creates its own world and deletes it at the end, so it can be run repeatedly. A run takes
about 3 seconds.
