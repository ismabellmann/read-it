# Agent context

## Project goal

Build read-it as a private, local-first EPUB reader. It presents book text as configurable reading cards, grouped into sets of up to ten. The product is not a social network: do not add public libraries, feeds, or sharing without an explicit product decision.

The user-approved roadmap is in [README.md](./README.md). Keep that checklist synchronized with implementation progress.
Follow the implementation-slice order in the README and complete each slice's acceptance criteria before advancing.

## Testing requirement

- Every code-producing slice must add and pass focused automated unit tests for its new logic and UI behavior.
- Exercise every API route through HTTP integration tests, including expected responses and failure cases; do not treat direct calls to internal handlers as API-call tests.
- Test frontend API clients with controlled/fake HTTP responses. Never call live third-party services from unit tests; use deterministic contract tests or local fakes for provider adapters.
- Run the relevant tests for both SQLite and PostgreSQL whenever a slice changes persistence or provider behavior.
- A slice is not complete until its tests pass and its README acceptance criteria are met. Design-only/documentation slices should define their test strategy but do not require code tests.

## Non-negotiable product constraints

- EPUBs are DRM-free imports processed and stored on the reader's device. Never upload EPUB files or extracted book text to the read-it backend.
- Parse embedded book metadata locally first. External metadata lookup during import requires reader opt-in, discloses what identifiers/providers are used, and never sends the EPUB or extracted text. Readers can edit metadata on each book's details screen.
- Sync account preferences and reading progress only. A reader must import the EPUB separately on each device.
- Reading remains useful offline and without an account; syncing requires sign-in and connectivity.
- Store the current reading location and percentage separately from completion. Completion is an explicit reader action.
- Reading cards are sized by reader preferences and grouped into sets of up to ten. Preserve chapter and paragraph structure where practical.
- Accounts and libraries are private by default. Google sign-in is the planned OAuth/OpenID Connect option.
- CWA means Calibre-Web Automated Next Gen. Its connector, like Hardcover sync, is a later opt-in feature; verify supported API/authentication before implementing it.
- Hardcover's API is GraphQL and currently documented as beta. Its progress model and known caveats are recorded in [README.md](./README.md); recheck docs and terms before implementation.

## Technical direction

- Frontend: React + TypeScript PWA; prefer browser APIs and CSS over a large UI component framework.
- Local book data: IndexedDB for EPUB files, extracted content, and local reading state; `localStorage` only for small preferences.
- Backend: ASP.NET Core on the current .NET LTS. Support SQLite by default for a single-host install and PostgreSQL as an optional server-configured provider. The existing PostgreSQL instance is hosted on TrueNAS; connect over a secured private network.
- Slice 2 architecture: See [docs/architecture.md](./docs/architecture.md). Deploy one API host; select the database at startup; keep PWA and API same-origin in production.
- Database design: See [docs/database-design.md](./docs/database-design.md) and its credential-free reference DDL for [PostgreSQL](./docs/database/schema.sql) and [SQLite](./docs/database/schema.sqlite.sql). Keep provider-specific EF Core migrations authoritative once the API is scaffolded.
- Select the database provider at server startup using deployment configuration. Never collect PostgreSQL credentials in the reader PWA; provider changes require an explicit data migration.
- SQLite is for a single API host on persistent local storage, not a network share. PostgreSQL is the option for stronger write concurrency or multiple API instances.
- Keep external progress providers behind separate adapters so local reading and first-party sync do not depend on CWA or Hardcover.
- Do not store authentication credentials in browser local storage. Surface import, storage, and sync errors clearly.
- Treat EPUB contents as untrusted input. Avoid unsafe HTML rendering and validate archive paths and resource sizes.
- Keep external metadata providers behind separate adapters. Verify current API access, terms, attribution, caching, and rate limits before implementation; treat Amazon Creators API access as conditional on eligibility.
- Route Hardcover GraphQL requests through the backend; do not expose Hardcover tokens to browser code or ask users to paste personal access tokens.
- Never commit secrets. Use .NET User Secrets for local development only and protected deployment secret storage in production. Keep Data Protection keys outside the database and protect the key ring at rest.

## Planned primary directories

The application directories below are proposed locations, not existing directories. Create them when the corresponding application work begins, and avoid empty scaffolding before then. The `docs/` entries are existing design references.

```text
docs/
  architecture.md       # Web/API hosting, provider selection, migration strategy
  ui-design.md           # User flows, screen sketches, and accessibility requirements
  database-design.md     # Account, progress, storage, and encryption design
  database/
    schema.sql           # Credential-free PostgreSQL reference schema
    schema.sqlite.sql    # Credential-free SQLite reference schema
apps/
  web/
    src/
      app/                 # App shell, routing, and PWA setup
      features/
        auth/              # Sign-in and account UI
        library/           # Private library and EPUB import
        reader/            # Reading cards, navigation, typography
        settings/          # Reader and privacy preferences
        sync/              # Progress sync status and controls
      lib/
        epub/              # EPUB parsing and content normalization
      storage/             # IndexedDB and local persistence
  api/
    src/
      ReadIt.Api/           # ASP.NET Core HTTP API and composition root
      ReadIt.Core/          # Progress, account, and provider-independent rules
      ReadIt.Infrastructure/ # Persistence, authentication, and provider adapters
tests/
  web/                     # Frontend behavior tests
  api/                     # Backend tests
```

Keep the initial implementation simple: use one ASP.NET Core API application with clear internal boundaries. Split deployables or add extra projects only when there is a concrete need. Update this proposed layout if the actual scaffold establishes a better convention.

## Progress sync contract (initial guidance)

The shared model should be independent of any external provider and contain only what sync needs, such as:

- A stable book identifier/fingerprint plus minimal display metadata.
- A reading locator and a percentage derived from the locally parsed book.
- Explicit completion state and update timestamp.

Do not sync chapter text, excerpts, EPUB resources, or the EPUB itself. Document how duplicate imports, editions with different layouts, concurrent updates, and provider limitations are handled before claiming cross-device progress is exact.

## Hardcover progress adapter guidance

Hardcover's [progress update guide](https://docs.hardcover.app/api/guides/updatingabooksprogress/) and [OAuth guide](https://docs.hardcover.app/api/oauth/) were reviewed on 2026-12-11. Treat these notes as integration guidance, not a guarantee that the beta API will remain unchanged.

- Link a local book to a Hardcover `book` and, where possible, the specific `edition`. Prefer a confirmed ISBN match; otherwise ask the reader to confirm title/author search results.
- Hardcover stores a library entry (`user_books`) and separate reading-session records (`user_book_reads`). A reader can have multiple read-throughs.
- Map local progress percentage to the linked edition's `pages` (`progress_pages`) or audiobook `audio_seconds` (`progress_seconds`). Hardcover calculates percentage from those totals; it does not store read-it's EPUB CFI or card locator. This mapping is approximate across editions and reflowable ebooks.
- Use Hardcover's `Currently Reading` status (`2`) to start a read and `Read` (`3`) only after the reader explicitly marks completion. Reaching the edition's total progress can itself finish the read, so avoid sending the exact total before explicit completion.
- OAuth authorization-code flow with PKCE is required. Request only the scopes needed: catalog lookup, library read, and library write (`read:catalog`, `read:library`, `write:library`). Keep API operations server-side. Protect refresh tokens and persist each rotated token exactly once; reuse of a rotated token can revoke the token chain.
- Handle provider errors/rate limits visibly and avoid automatic high-frequency writes. Keep read-it's local progress authoritative unless the reader enables Hardcover sync and resolves any conflicting remote progress.
- The docs warn the API is beta and that commercial use of user-owned data must be on behalf of a user who authorized access. Recheck current OAuth/API docs and usage terms before shipping a public integration.
