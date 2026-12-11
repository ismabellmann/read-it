# Agent context

## Project goal

Build read-it as a private, local-first EPUB reader. It presents book text as configurable reading cards, grouped into sets of up to ten. The product is not a social network: do not add public libraries, feeds, or sharing without an explicit product decision.

The user-approved roadmap is in [README.md](./README.md). Keep that checklist synchronized with implementation progress.

## Non-negotiable product constraints

- EPUBs are DRM-free imports processed and stored on the reader's device. Never upload EPUB files or extracted book text to the read-it backend.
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
- Backend: ASP.NET Core on the current .NET LTS. It stores account data, preferences, and progress, not book content.
- Keep external progress providers behind separate adapters so local reading and first-party sync do not depend on CWA or Hardcover.
- Do not store authentication credentials in browser local storage. Surface import, storage, and sync errors clearly.
- Treat EPUB contents as untrusted input. Avoid unsafe HTML rendering and validate archive paths and resource sizes.
- Route Hardcover GraphQL requests through the backend; do not expose Hardcover tokens to browser code or ask users to paste personal access tokens.

## Planned primary directories

The repository is currently at the documentation stage; these are proposed locations, not existing directories. Create them when the corresponding application work begins, and avoid empty scaffolding before then.

```text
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
