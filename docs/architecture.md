# Application architecture

**Status:** Approved Slice 2 architecture; bootable shell and database-provider foundation implemented.

**Scope:** Bootable React + TypeScript PWA and ASP.NET Core API with SQLite/PostgreSQL provider selection.

**Runtime target:** Current .NET LTS (currently .NET 10 LTS).

This is one deployable application with clear internal boundaries, not a set of independently deployed services. Slice 2 establishes the shell and database foundation; book import, sign-in, and reader features arrive in later slices.

## Runtime shape

```text
Development:
Browser -> Vite dev server -> /api proxy -> ASP.NET Core API -> selected database

Self-hosted production:
Browser -> ASP.NET Core host
             ├── static React PWA assets
             ├── /api/* endpoints
             └── selected SQLite or PostgreSQL provider
```

In production, serve the built PWA and API from one origin. This avoids introducing CORS configuration and keeps the path open for secure cookie-based authentication later. During development, Vite serves the frontend and proxies `/api` to the local API.

The PWA service worker caches only the application shell and versioned static assets. It must not cache API responses or any future authentication/provider responses. The service worker does not make server data available offline; offline book data is added later in the browser's IndexedDB.

## Repository and project boundaries

```text
apps/
  web/                         # React, TypeScript, Vite, CSS, PWA shell
  api/
    ReadIt.sln
    src/
      ReadIt.Api/              # One ASP.NET Core host, routes, health, composition
      ReadIt.Core/             # Provider-neutral domain types/rules when introduced
      ReadIt.Infrastructure/   # EF Core model, provider contexts, persistence
    tests/
      ReadIt.Api.Tests/        # API/health and provider migration integration tests
tests/
  web/                         # Focused frontend tests when UI behavior is introduced
```

Keep all backend projects in one solution and deploy only `ReadIt.Api`. Add domain or infrastructure projects only when they contain real code for this slice; do not create empty scaffolding. Provider-specific migration sets remain separated even though the app has one API host.

## Frontend dependency policy

- Runtime UI dependencies: `react` and `react-dom`.
- Build/type-check dependencies: Vite and TypeScript.
- Use native CSS and browser APIs. Do not add a component framework, router, state library, or EPUB parser in this slice.
- Use a small web manifest and a minimal app-shell service worker. Add a PWA package only if a concrete service-worker requirement proves too complex to maintain with the native platform APIs.
- Keep provider credentials and database configuration out of the web bundle.

The initial app shell should show the read-it identity and a clear placeholder for the upcoming local library, without implying that book import or authentication is implemented already.

## Database provider selection

Select one provider once when the server starts:

| Setting | Default / behavior |
| --- | --- |
| `Database:Provider` | Defaults to `Sqlite`; accepts only `Sqlite` or `PostgreSql`. |
| `Database:SqlitePath` | Defaults to `<content-root>/data/readit.db`; production must map it to a persistent local volume. Ignore the local `data/` directory and SQLite database files in Git. |
| `ConnectionStrings:PostgreSql` | Required only when `Database:Provider=PostgreSql`; injected into the server from deployment secrets. |

ASP.NET Core environment-variable equivalents include `Database__Provider`, `Database__SqlitePath`, and `ConnectionStrings__PostgreSql`. Local development may use .NET User Secrets (outside the repo, not encrypted); production must use protected deployment secrets/environment injection.

Configuration rules:

- No database choice, host, user, or password is collected by the reader PWA.
- Invalid provider names and missing PostgreSQL configuration fail with a clear startup/configuration error; do not silently fall back to SQLite.
- SQLite's default path is a persistent local filesystem file, not a network share. The service account needs access only to its data directory.
- Production PostgreSQL configuration must use `SSL Mode=VerifyFull` so the server certificate and hostname are validated, in addition to the private-network restrictions described in [database-design.md](./database-design.md). Non-production local test environments may use a local PostgreSQL connection without TLS.
- Switching providers requires an explicit backup and data migration, followed by a server restart with the new setting. It is not a live UI toggle.

## EF Core model and migrations

Keep the relational model provider-portable and align it with [database-design.md](./database-design.md). The reference DDL in [schema.sql](./database/schema.sql) and [schema.sqlite.sql](./database/schema.sqlite.sql) is documentation; provider-specific EF Core migrations are authoritative.

Use one shared entity model with **two provider-specific `DbContext` types and migration sets** (SQLite and PostgreSQL). This keeps each provider's generated schema history isolated without deploying separate API applications. EF Core's official guidance supports maintaining separate migration sets per provider, including a context type per provider; verify the exact generated migrations and snapshots in both tests before treating the model as complete. See [EF Core migrations with multiple providers](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/providers).

Apply migrations explicitly:

- Provide a documented EF migration command or a dedicated `--migrate` command for the selected provider.
- Do not have every API replica automatically mutate the schema on ordinary startup; multiple hosts can race. A deployment applies migrations once before starting/updating the API.
- The API readiness check should report an unavailable database or unapplied schema clearly; liveness should only report that the process is running.
- Test that each provider's migration set creates the complete schema and that a second migration run is a no-op.

Use the Microsoft SQLite provider and the Npgsql EF Core provider compatible with the selected .NET/EF Core major version. EF Core providers typically do not work across major versions; check the provider compatibility table and release notes when scaffolding. See [EF Core providers](https://learn.microsoft.com/en-us/ef/core/providers/).

The provider-specific migration sets live under `apps/api/src/ReadIt.Infrastructure/Persistence/Migrations/Sqlite` and `.../PostgreSql`. They are tested against real SQLite and PostgreSQL engines.

## API shell and local development

Slice 2 exposes only health/readiness endpoints and the static PWA shell. Do not add book-upload, account, progress, or metadata-provider endpoints until their roadmap slices. Health responses must not reveal connection strings, SQL, stack traces, or secrets.

Developer workflow from the repository root:

1. Install the selected .NET LTS SDK and a Node.js LTS runtime.
2. Run `npm --prefix apps/web ci` and `dotnet restore apps/api/ReadIt.sln`.
3. Configure `Database__Provider=PostgreSql` and the connection string through .NET User Secrets or server-side environment injection only when PostgreSQL is selected.
4. Run the API with its `http` launch profile and `npm --prefix apps/web run dev`; Vite proxies `/api` to `http://localhost:5033`.
5. Apply the selected provider's migrations explicitly with `dotnet run --project apps/api/src/ReadIt.Api --launch-profile http -- --migrate`.
6. Run `npm --prefix apps/web test` and `dotnet test apps/api/ReadIt.sln`. Set `READIT_TEST_POSTGRESQL_CONNECTION_STRING` to a disposable PostgreSQL test database to run the PostgreSQL migration integration test; without it, that test is reported as skipped.
7. Build the PWA with `npm --prefix apps/web run build`, then build/publish the API. Vite writes production assets to the API's ignored `wwwroot/`; the API serves them from the same origin.

Do not include real database credentials in sample settings, `.env` files, tests, CI logs, or command output. Add a gitignored local SQLite data directory and document that local database files are not committed. Health and readiness routes are `/api/health/live` and `/api/health/ready`; readiness remains unavailable until the explicit migration command has completed.

## Acceptance and verification

- Add focused unit tests in every code-producing slice. Test API endpoints through HTTP integration requests (success and expected failure cases), not only by calling internal methods. Test frontend API clients with deterministic/fake HTTP responses; do not invoke live external providers from automated unit tests.
- SQLite is the no-configuration default and creates/opens a database file at the configured path.
- PostgreSQL works when selected and configured server-side; broken/missing connection settings surface actionable errors and never fall back to SQLite.
- Both provider-specific migration sets create the intended schema; provider integration tests exercise migrations against real SQLite and PostgreSQL engines.
- The API health and readiness endpoints return useful status without disclosing secrets.
- The React shell builds and loads on mobile/desktop viewports; the PWA manifest/service worker cache only the static shell and make no book/API-data storage claims.
- Production PWA/API requests are same-origin; local Vite development proxies API traffic.
- No auth, library, EPUB parsing, metadata lookup, or progress-sync features are claimed as implemented in this slice.
