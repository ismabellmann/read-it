# read-it

read-it is a private, local-first EPUB reader that turns books into short, swipeable reading cards. Readers control the typography and text density, while the app preserves the book's chapters and paragraphs as much as possible.

## Product principles

- **Private by default:** Reader accounts and libraries are private. Public profiles, social feeds, and sharing are out of scope unless deliberately added later.
- **Books stay on the device:** DRM-free EPUB files and their extracted text are processed and stored in the browser, never uploaded to read-it's backend.
- **Sync progress, not books:** An account can sync reading progress and preferences. To read on another device, import the EPUB on that device too.
- **Reader-controlled completion:** Track the reading position and percentage, but only mark a book complete when the reader explicitly does so.
- **Lightweight interface:** Build the UI with React and TypeScript, favoring native browser features and CSS over a large component library.

## How reading works

1. Import a DRM-free EPUB in the browser.
2. Review its book details and choose reading preferences: text density, font, font size, margins, and line spacing.
3. Read the book in cards sized to those preferences. Cards are grouped into sets of up to ten, with chapter navigation and a clear way to continue reading.
4. Save the current location and progress locally; optionally sync progress and preferences when signed in.

The card layout is inspired by short-form, multi-slide reading, but read-it is a book reader—not a social-posting app. Card boundaries should avoid splitting paragraphs or separating headings from their text when reasonably possible.

## Planned technical direction

- **Web app:** React + TypeScript, installable as a Progressive Web App (PWA).
- **Local book storage:** IndexedDB for EPUB files, parsed content, and local reading state. Use `localStorage` only for small preferences. Request persistent browser storage where supported, while explaining that it is not a backup.
- **EPUB support:** Use a focused EPUB parsing library. Process imports in the browser and safely handle untrusted archive contents.
- **Book metadata:** Use embedded EPUB metadata first. Offer explicit, optional online lookup from Open Library, Google Books, Hardcover, and—if eligible under its current program—Amazon. Send only reader-approved title/author/ISBN queries, never book files or extracted text; review provider terms and attribution/caching rules before implementation.
- **Backend and database:** ASP.NET Core on the current .NET LTS, providing account, progress, and preference-sync APIs. Support SQLite by default for a single-host self-hosted install and PostgreSQL as an optional server-configured provider, including the existing TrueNAS instance over a secured private connection. Do not add book-upload endpoints.
- **Authentication:** Google sign-in using OpenID Connect. Keep session credentials out of browser local storage.
- **Integrations:** Design progress sync so CWA (Calibre-Web Automated Next Gen) and Hardcover can be added as opt-in providers. Hardcover's documented progress model is summarized below; verify CWA's supported API and authentication before implementing its connector.

## Database design and secrets

The shared data model, privacy boundaries, indexes, and encryption approach are documented in [docs/database-design.md](./docs/database-design.md), with credential-free reference DDL for [PostgreSQL](./docs/database/schema.sql) and [SQLite](./docs/database/schema.sqlite.sql).

The backend stores account identities, minimal per-user book metadata, reading locations/progress, reader preferences, and optional provider connections. EPUB files, extracted text, and generated reading cards stay in browser storage. Google sign-in does not require storing user passwords. Provider credentials are encrypted by the backend and are never indexed as plaintext.

Choose the database provider in server-side deployment configuration before startup; do not collect database credentials in the reader UI or store them in browser storage. SQLite needs a persistent local file and no database service. PostgreSQL connection details come from server-side secrets. Changing providers later requires an explicit backup and data migration, not a live toggle.

Use .NET User Secrets only for local development; it stores secrets in a local file outside the repository but does not encrypt that file. Production secrets and the ASP.NET Core Data Protection key ring must be stored separately from source code and the application database, using protected deployment storage. Do not put credentials or encryption keys in `appsettings.json`, SQL scripts, or commits.

## Hardcover progress sync

Research based on Hardcover's [API getting started guide](https://docs.hardcover.app/api/getting-started/), [OAuth guide](https://docs.hardcover.app/api/oauth/), and [progress update guide](https://docs.hardcover.app/api/guides/updatingabooksprogress/), reviewed December 11, 2026.

- Hardcover uses GraphQL. A user's library entry (`user_books`) has a book status and optional edition; each reading session or re-read is a separate `user_book_reads` record.
- To sync a reading session, set its `progress_pages` for a paginated edition or `progress_seconds` for an audiobook. Hardcover derives the percentage from the selected edition's page count or audio duration; it does not accept read-it's EPUB locator.
- Changing a library entry to **Currently Reading** (status `2`) starts a read. Changing it to **Read** (status `3`) finishes the read. Hardcover also finishes a read if progress reaches the edition's full page count or audio duration.
- Match/link the Hardcover book and edition explicitly. ISBN is a useful match when available; title/author search should be confirmed by the reader. Since EPUB reflow and print/ebook editions differ, a percentage-to-page conversion is approximate, not an exact shared location.
- Keep Hardcover as an opt-in provider and connect with Hardcover OAuth, requesting only required scopes (`read:catalog`, `read:library`, `write:library`). Send requests through the backend, keep tokens out of browser storage, and securely persist rotated refresh tokens. Do not ask readers to paste personal API tokens.
- Preserve read-it's explicit-completion rule: do not send a value equal to the selected edition's total pages/seconds until the reader marks the book complete, because Hardcover may automatically mark it Read at the end.
- Hardcover describes its API as beta and subject to change. Its documentation also restricts commercial access to user-owned data unless acting on behalf of a user who has authorized access; confirm current terms before a public/commercial release.

## Development roadmap

Items are unchecked until implemented and verified. Keep this roadmap current as work lands.

### 0. Product and architecture decisions

- [x] Define the private, local-first reading experience.
- [x] Decide that EPUB files never leave the reader's device.
- [x] Separate reading position, percentage, and explicit completion.
- [x] Defer CWA connector details until its API and sync behavior are verified.
- [x] Review Hardcover's documented OAuth and progress model; record mapping and limitations below.
- [x] Design a provider-portable data model and add credential-free SQLite/PostgreSQL SQL reference schemas.
- [x] Choose SQLite as the no-setup default and PostgreSQL as an optional server-configured provider; keep DB credentials out of the reader UI.

### Implementation slices

Build in this order, starting with design and then delivering vertical implementation slices. Each implementation slice should leave the app in a working, testable state before the next begins. Every code-producing slice must include focused unit tests; API routes and frontend API clients must also be exercised with HTTP request tests using deterministic test servers/fakes (never live third-party services). Run relevant SQLite/PostgreSQL tests when persistence changes. Reading must remain useful offline and signed out throughout.

#### Slice 1: User flows and UI design

Approved specification: [docs/ui-design.md](./docs/ui-design.md). Reviewed and approved December 11, 2026.

- [x] Map the key flows: first launch, EPUB import, private library, reading, settings, sign-in, and optional sync.
- [x] Sketch the library, book details/edit metadata, import/validation/metadata lookup, reader, settings, sign-in, sync-status, and error/empty states.
- [x] Define a lightweight, mobile-first visual system for typography, spacing, card layout, navigation, and interactive states.
- [x] Include a reading-card footer with the book title/author and global range for the current set (for example, `1984 · George Orwell` and `1/10`, then `11/20`).
- [x] Disclose and opt in before external metadata providers receive book identifiers; keep lookup failure non-blocking.
- [x] Include accessibility requirements for contrast, keyboard/touch use, focus, and text resizing.

**Done:** The main screens and transitions are documented at mobile and desktop sizes, including offline/signed-out and failure states, and the reader approved the design.

#### Slice 2: Bootable app and database providers

- [x] Follow the [Slice 2 architecture design](./docs/architecture.md): one ASP.NET Core API host serves the production PWA and API from the same origin.
- [x] Scaffold the React + TypeScript + Vite shell using only essential UI dependencies; add a static-shell manifest/service worker.
- [x] Select the database once at server startup: SQLite by default, PostgreSQL by explicit deployment configuration; fail clearly on invalid/missing config.
- [x] Add provider-specific EF Core contexts/migration sets and integration tests against actual SQLite and PostgreSQL engines.
- [x] Add separate liveness/readiness checks and an explicit migration command; do not race schema migrations across API replicas.
- [x] Add unit tests for the shell/database configuration and HTTP integration tests for health routes and provider migrations.
- [x] Add local Vite proxy, production static-asset hosting, developer instructions, and secret-safe config without collecting DB credentials in the PWA.
- [x] Ignore local database/data files and local secret/config artifacts in Git; include only credential-free examples.

**Done — December 11, 2026:** The production PWA and API run same-origin; SQLite works by default and PostgreSQL works when selected server-side; both providers' migrations, provider integration tests, unit tests, and API HTTP tests pass. No database secret is in source control or browser storage.

#### Slice 3: Safe local import and private library

- [ ] Choose an EPUB parser and verify reading-order, chapter, and locator support.
- [ ] Import DRM-free EPUBs in the browser; validate archive paths and resource sizes.
- [ ] Store the EPUB and extracted content only in IndexedDB, with clear storage and removal behavior.
- [ ] Show an on-device library with embedded metadata and clear import errors.
- [ ] Use the reader-provided *Frankenstein* EPUB as a local import test fixture when available; do not commit the book file.

**Done when:** An imported book remains available after reload and offline; removing it clears local book data; network inspection confirms the EPUB and extracted text are never sent to the API.

#### Slice 4: Optional online book metadata lookup

- [ ] During import, automatically query selected Open Library, Google Books, and Hardcover providers only after explicit opt-in; send only title/author/ISBN identifiers.
- [ ] Keep provider requests behind isolated adapters and server-side configuration; disclose each provider and the identifiers sent before the first query.
- [ ] Show candidate source and edition details, let the reader confirm/apply a result, and retain embedded metadata when lookup is disabled, skipped, or unmatched.
- [ ] Add an Edit metadata section to every book's details screen; persist selected/manual metadata locally and allow an explicit refresh lookup.
- [ ] Verify and honor each provider's API access, rate limits, attribution, caching, and content-display terms.
- [ ] Treat Amazon as conditional: investigate current Creators API eligibility and terms before offering it; do not depend on deprecated PA-API 5.

**Done when:** With opt-in enabled, import searches only the selected providers using minimal identifiers and lets the reader confirm results; with opt-in disabled or offline, import continues using embedded metadata. Every book's details screen can edit its metadata, provider results are never silently applied, and lookup failures leave the local book usable.

#### Slice 5: Offline card reader and local progress

- [ ] Normalize chapters and paragraphs, then create configurable cards grouped into sets of at most ten.
- [ ] Add reader controls for text density, font, size, margins, line height, and paragraph preservation.
- [ ] Save and restore a structural locator and percentage separately from explicit completion.
- [ ] Support chapter navigation and explicit mark-complete/undo actions.
- [ ] Make the core reading flow installable and usable offline.

**Done when:** Readers can import, read, leave, and resume a book offline; card-boundary and progress tests pass; reaching 100% alone does not mark completion.

#### Slice 6: Google sign-in and private accounts

- [ ] Add Google OpenID Connect sign-in, sign-out, and private account identity mapping.
- [ ] Use secure server-managed sessions; never store authentication credentials in browser local storage.
- [ ] Keep library import and reading available without signing in.

**Done when:** A reader can use the local app signed out, then sign in without uploading EPUB data or losing local state.

#### Slice 7: First-party progress and preference sync

- [ ] Sync only minimal book metadata/fingerprint, locator, percentage, explicit completion, and reader preferences.
- [ ] Keep local progress authoritative and define duplicate-import and concurrent-update behavior.
- [ ] Queue or retry offline changes safely and surface sync failures.
- [ ] Verify sync behavior with both SQLite and PostgreSQL.

**Done when:** The same reader can import the EPUB on a second device and resume from synced progress; no EPUB, extracted text, or generated card content is stored by the API.

#### Slice 8: Optional Hardcover progress connector

- [ ] Recheck Hardcover API, OAuth scopes, beta status, and terms before implementation.
- [ ] Link books/editions with reader confirmation where matching is uncertain.
- [ ] Add explicit opt-in OAuth sync through the backend, mapping progress to the linked edition's pages or audio duration.
- [ ] Keep Hardcover completion aligned with read-it's explicit completion rule and handle refresh-token rotation safely.

**Done when:** A reader can connect/disconnect Hardcover, review the linked edition, control sync, and see provider errors without exposing tokens to the browser.

#### Slice 9: CWA feasibility, then optional connector

- [ ] Verify CWA's supported API/authentication and progress model; document network/self-hosting requirements.
- [ ] Implement a separate opt-in connector only for documented, supported progress operations.
- [ ] Keep book files and extracted text out of CWA sync.

**Done when:** CWA behavior has been verified against a supported test setup and readers can see/resolve sync errors.

#### Slice 10: Self-host and release readiness

- [ ] Document SQLite single-host deployment and PostgreSQL configuration for a secured private network.
- [ ] Document backup/restore, encrypted Data Protection keys, account deletion, and storage limitations.
- [ ] Verify accessibility, keyboard/touch navigation, responsive layouts, and PWA offline behavior.
- [ ] Run the complete web/API test suites against both database providers.

**Done when:** A new self-hoster can deploy using SQLite without a separate DB service, or configure PostgreSQL server-side without entering DB credentials in the reader UI.

## Project context for coding agents

See [AGENTS.md](./AGENTS.md) for the durable product constraints, architectural guidance, and planned directory layout. Treat the roadmap above as the project checklist; update it when roadmap work is completed or the agreed scope changes.
