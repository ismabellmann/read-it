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
- **Backend:** ASP.NET Core on the current .NET LTS, providing account, progress, and preference-sync APIs. Do not add book-upload endpoints.
- **Authentication:** Google sign-in using OpenID Connect. Keep session credentials out of browser local storage.
- **Integrations:** Design progress sync so CWA (Calibre-Web Automated Next Gen) and Hardcover can be added as opt-in providers. Hardcover's documented progress model is summarized below; verify CWA's supported API and authentication before implementing its connector.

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

### 1. Product and technical foundation

- [ ] Define the import, library, reader, settings, and sign-in user flows.
- [ ] Choose the EPUB parser and verify support for reading order, chapters, and reliable reading locations.
- [ ] Define a provider-neutral progress format, including book identity, locator, percentage, completion, and update time.
- [ ] Set up the React + TypeScript PWA and ASP.NET Core API projects with focused tests and local development instructions.

### 2. Local EPUB reading

- [ ] Import and validate DRM-free EPUBs in the browser without sending book content to a server.
- [ ] Store the original EPUB and extracted book content in IndexedDB; handle storage limits and removal clearly.
- [ ] Build a private library with book details, import status, and reading progress.
- [ ] Implement adjustable typography and text density, plus chapter-aware cards grouped into sets of up to ten.
- [ ] Save and restore reading position offline; support marking a book complete and undoing completion.
- [ ] Make the reader installable and usable offline as a PWA.

### 3. Accounts and first-party progress sync

- [ ] Add Google sign-in and private reader accounts.
- [ ] Add API persistence for account preferences and progress only; do not persist EPUB files or extracted book text.
- [ ] Sync progress and preferences across devices, with documented behavior for concurrent updates and duplicate imports.
- [ ] Keep local reading functional when signed out or offline, and report sync errors instead of silently dropping them.

### 4. Optional external progress providers

- [ ] Verify CWA's supported API/authentication and progress-sync capabilities; document any self-hosting or network requirements.
- [ ] Implement CWA progress sync as an explicit opt-in connector, without transferring EPUB files.
- [ ] Recheck Hardcover API status, scopes, and terms before implementation; docs currently describe a beta API.
- [ ] Implement Hardcover progress sync as a separate explicit opt-in connector.
- [ ] Show sync status and errors, and define how conflicting or unsupported progress values are handled.

### 5. Release readiness

- [ ] Test EPUB parsing, card boundaries, progress restoration, offline behavior, and sync conflicts.
- [ ] Check accessibility, keyboard and touch navigation, and responsive layouts.
- [ ] Add user-facing privacy, storage, data deletion, and backup guidance.
- [ ] Document deployment, account configuration, and supported browser limitations.

## Project context for coding agents

See [AGENTS.md](./AGENTS.md) for the durable product constraints, architectural guidance, and planned directory layout. Treat the roadmap above as the project checklist; update it when roadmap work is completed or the agreed scope changes.
