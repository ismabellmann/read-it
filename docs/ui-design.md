# UI design

**Status:** Slice 1 design approved for implementation on December 11, 2026.

**Product:** Private, local-first EPUB reader.

**Visual direction:** Calm, bookish, paper-like.

**Navigation:** Touch swipe plus visible controls and keyboard support.

**Theme:** Follow the system preference by default, with a manual light/dark override.

This design describes screens and interaction states before implementation. It is not a social feed: reading cards are a focused book-reading surface, not user posts.

## Design principles

- Make importing and resuming a book the primary library actions.
- Keep book content on the device and make offline/signed-out state understandable.
- Keep the reading surface quiet and configurable; put controls out of the text flow.
- Swipe is an enhancement, never the only way to navigate.
- Use React, semantic HTML, and CSS; avoid a large UI component framework.
- Prefer system font stacks and local assets so the PWA remains fast and works offline.

## Main user flows

### First visit and local reading

```text
Open app
  -> Empty library
  -> Import EPUB
  -> Validate and extract on device
     -> Import error: explain the issue and offer retry/remove
     -> Success: show embedded metadata
     -> If online lookup is opted in, query selected providers with title/author/ISBN
     -> Compare results; choose a match or keep embedded metadata
  -> Review book details and reading preferences
  -> Preview reading card
  -> Start reading
  -> Save location locally while reading
```

Sign-in and online metadata lookup are optional and are not part of this flow's critical path. The default is no external lookup until the reader opts in and sees which identifiers will be sent to which providers. Never send the EPUB, extracted text, or chapter content to a metadata provider.

### Returning reader

```text
Open app (online or offline)
  -> Local library
  -> Continue reading or open a book
  -> Restore saved location
  -> Navigate by swipe, buttons, keyboard, or chapter list
```

If offline, local reading remains available. Sync controls show a clear offline/pending state without blocking the reader.

### Settings and appearance

```text
Library -> Settings
  -> Reader defaults (density, font, size, margins, line height)
  -> Appearance (System / Light / Dark)
  -> Optional account and sync settings
```

Book-specific reading preferences can override defaults. Settings changes update a live preview and are saved locally; account preference sync is optional.

Metadata lookup has its own privacy controls in settings: an overall opt-in, provider-by-provider enable/disable, and a summary of identifiers sent. Default the overall opt-in and each provider to off. Enabling a new provider requires showing its disclosure before the first query.

### Sign-in and progress sync

```text
Settings or sync status -> Explain what sync stores
  -> Sign in with Google
  -> Review/enable progress and preference sync
  -> Show last sync, pending changes, or an actionable error
```

No EPUB or extracted text is uploaded. A reader can sign out and continue using local books.

### Completion

Reaching the final card or 100% progress does not silently mark a book complete. Present an explicit **Mark as finished** action; allow undo. Keep current position/percentage visible independently of completion.

## Screen sketches

These are structural wireframes, not final pixel measurements.

### Library: mobile

```text
+----------------------------------+
| read-it                 Settings |
+----------------------------------+
| Your library                     |
|                                  |
| [ Import a DRM-free EPUB ]       |
|                                  |
| Continue reading                 |
| +------------------------------+ |
| | Cover  Book title            | |
| |        Author                | |
| |        42%  [Continue]       | |
| +------------------------------+ |
|                                  |
| All books                        |
| ...                              |
+----------------------------------+
| On this device          Offline  |
+----------------------------------+
```

The empty state replaces the book lists with a short explanation and the same import action. Do not imply the library is in cloud storage.

### Library: desktop

```text
+----------+----------------------------------------------+
| read-it  | Your library                  Import EPUB    |
|          |                                              |
| Library  | Continue reading                            |
| Settings | +----------------+  +----------------+        |
|          | | Book cover     |  | Book cover     |        |
|          | | Title / author |  | Title / author |        |
|          | | Progress       |  | Progress       |        |
|          | +----------------+  +----------------+        |
|          | All books                                   |
|          | [book grid/list]                            |
+----------+----------------------------------------------+
| Stored on this device                    Offline       |
+---------------------------------------------------------+
```

Use a responsive grid or list depending on available width; avoid tiny cover-only cards as the sole way to identify a book.

### Book details

Selecting a book opens its private details screen (a book profile, not a social account page).

```text
+----------------------------------+
| < Library          Book details  |
+----------------------------------+
| [Cover]  1984                    |
|          George Orwell           |
|          Metadata: EPUB          |
|                                  |
| Reading progress          42%    |
| [Continue reading]               |
|                                  |
| Book information                 |
| Title / author / ISBN / language |
| [Edit metadata]                  |
| [Refresh metadata] (if enabled)  |
+----------------------------------+
```

Show title, author, optional cover, reading progress, and metadata source. **Edit metadata** lets the reader change title, subtitle, author, ISBN, language, publisher, and description where available. Keep edits local to that book and let the reader save or cancel. **Refresh metadata** uses the same disclosure and review rules as import.

### Reader: mobile

```text
+----------------------------------+
| < Library      Book title   ...  |
| Chapter 3                    42% |
+----------------------------------+
|                                  |
|          Chapter heading         |
|                                  |
|  Reading text uses a comfortable |
|  measure and the reader's chosen |
|  font, size, spacing, and margins.|
|                                  |
|  Paragraphs stay intact when     |
|  practical.                      |
|                                  |
+----------------------------------+
| 1984 · George Orwell       1/10 |
| [Previous]                [Next] |
+----------------------------------+
```

The footer repeats the book title and author with the global slide range for the current ten-card set: `1/10`, then `11/20`, and so on. The slash means “slides 1 through 10,” not a fraction. Keep previous/next buttons visible; touch swipes supplement them. The overflow menu contains chapter navigation, reader settings, and explicit completion.

### Reader: desktop

```text
+----------+----------------------------------------------+
| Library  | Book title                    42%      ...   |
| Chapters |                                              |
| Ch. 1    |       +--------------------------+           |
| Ch. 2    |       | Chapter heading          |           |
| Ch. 3    |       |                          |           |
|          |       | Reading text ...         |           |
|          |       |                          |           |
|          |       +--------------------------+           |
|          |        1984 · George Orwell          1/10    |
|          |        [Previous]                   [Next]   |
+----------+----------------------------------------------+
```

Constrain the reading measure for comfortable line length. Chapter navigation may collapse into a drawer on narrow screens.

### Reading-card footer

Each card has a quiet footer below the reading text. Show the book title and author on the left and the global card-number range for its set on the right. For *1984* by George Orwell, the first set shows `1984 · George Orwell` and `1/10`; the next set shows `11/20`. The slash separates the inclusive first and last card numbers, not a fraction. The final set shows its actual ending number (for example, `91/96`), not a padded range.

The range describes the set of up to ten cards, not the current card's ordinal or the book's percentage. If the reader changes slicing preferences and the card boundaries are recalculated, derive the displayed ranges from that current local card sequence. Keep the footer text selectable, high-contrast in both themes, and visible without covering reading content.

### Import and preference preview

During import, keep the progress and source activity visible without blocking the rest of the app:

```text
Importing on this device
Checking EPUB structure... Done
Saving book locally... Done
Metadata lookup: Google Books... Searching

Only title, author, and ISBN are sent.
[Skip lookup]                       [Cancel import]
```

If lookup is disabled, show embedded metadata and proceed directly to the preview. If offline or a provider fails, say so plainly and offer retry; do not discard the local import or present a provider failure as an import failure.

After local validation, show the metadata found in the EPUB and import status. If the reader previously opted in to online lookup and enabled one or more providers, run the lookup as part of this import step and show which provider is being queried. The first time online lookup is enabled, disclose that the app sends the book's title, author, and/or ISBN to the selected external catalog; never send the EPUB, extracted text, or chapter content. If lookup is off, offline, or fails, continue with embedded metadata and offer a retry/lookup action.

Show the provider/source and edition identifiers for each result. Prefer a confirmed ISBN match; otherwise let the reader compare title, author, language, publisher, and edition, then explicitly select a match or keep/edit the embedded metadata. A lookup can run automatically after opt-in, but never silently overwrite fields or apply a result without reader confirmation. Respect provider-specific attribution, caching, rate-limit, and display requirements; only retain/cache fields or cover images when the provider permits it. Save selected and manually edited metadata to the local book record and expose it later through **Edit metadata** on that book's details screen.

After metadata review, provide a small set of reading presets (for example, compact, standard, relaxed) plus controls for target words, font, size, margins, and line height. Explain that card length is approximate because paragraph and chapter boundaries are preserved when practical. The user can skip both metadata lookup and detailed customization and start reading with defaults.

### Optional metadata providers

Metadata lookup is an opt-in online step of EPUB import, separate from local parsing and progress sync. First parse embedded EPUB metadata locally, then send only the minimum identifiers needed for the reader-selected provider search. Keep provider adapters isolated so providers can be enabled independently, and make the lookup work without sending book contents. If online lookup is disabled, import and reading continue using embedded metadata.

Candidate providers are Open Library, Google Books, Hardcover, and Amazon. Their API access and terms were reviewed on December 11, 2026; verify again before implementation:

- [Open Library API](https://openlibrary.org/developers/api): designed for human-centered lookup, not as a high-traffic third-party data backend. Identify the app with a `User-Agent` and contact, honor rate limits, and cache responses where permitted.
- [Google Books API](https://developers.google.com/books/docs/v1/using): supports public-volume search; public requests require an API key or OAuth token. Keep any application API key in server configuration, never the PWA bundle.
- [Hardcover search guide](https://docs.hardcover.app/api/guides/searching/): provides GraphQL catalog search with `read:catalog`. The API is beta; use Hardcover OAuth for the reader, request only `read:catalog` for metadata lookup, and request library-write scopes only if the reader separately enables progress sync.
- [Amazon Creators API](https://affiliate-program.amazon.com/creatorsapi/docs/en-us/introduction): the former PA-API 5 is deprecated. Current Creators API access requires Amazon Associates enrollment and at least 10 qualifying sales in the past 30 days, so Amazon lookup is conditional on eligibility and active program terms; do not promise it as a guaranteed provider.

Do not scrape provider websites as a fallback. If a provider is unavailable, rate-limited, or not configured/eligible, explain that and keep local metadata editable.

### Settings and sync state

Settings are grouped into **Reading**, **Appearance**, **Storage**, and **Account & sync**. Show local storage usage/removal controls. If signed out, explain that signing in is only needed for sync. If sync is unavailable, show whether changes are pending and provide retry; never make a failed sync look successful.

```text
Settings
  Reading        Text density, font, margins...
  Appearance     System / Light / Dark
  Metadata       Online lookup: Off
                 Providers: Open Library, Google Books...
                 What identifiers are shared
  Storage        Local usage, remove books
  Account & sync Sign in with Google (optional)
```

The settings layout is a single-column panel on mobile and a narrow navigation rail plus content panel on desktop. Database configuration is a server deployment concern and must not appear in reader settings.

### Sign-in and sync states

```text
Account & sync
Not signed in
Your books stay on this device. Sign in only to sync progress
and reading preferences.
[Continue with Google]

Signed in · Sync up to date
Last synced just now
[Manage sync] [Sign out]
```

When signed out, offline, or sync is pending, keep local reading enabled. A sync error includes a short explanation, pending/saved status, and **Retry** action. Signing out does not remove local books or progress.

### Empty and error states

- **Empty library:** Explain that books are stored on this device; show **Import EPUB**.
- **Invalid/DRM-protected or unsupported EPUB:** Explain what could not be opened and offer retry/remove; preserve existing library items.
- **Local storage full/unavailable:** Explain that the book was not saved, provide storage-management guidance, and do not claim import success.
- **No metadata match/provider unavailable:** Keep embedded metadata and manual edit available; offer retry without blocking reading.
- **Offline/pending sync:** State that changes remain local and pending; offer retry when connected.
- **Fatal app/API failure:** Provide a recoverable error and keep any locally accessible library/reading actions available.

Announce status changes to assistive technology; do not rely on color or transient toast messages alone.

## Visual system

- **Surfaces:** Warm off-white page background and slightly lighter reading surface in light mode; dark charcoal surfaces in dark mode.
- **Text:** High-contrast primary text, muted secondary labels, restrained accent color for primary actions and progress.
- **Typography:** Comfortable serif reading default with sans-serif option; system fonts first. UI labels remain compact sans-serif.
- **Spacing:** Generous padding around reading text; denser spacing in library metadata and controls.
- **Shape:** Subtle borders and modest corner radius. Avoid social-feed badges, reaction affordances, and decorative elements that compete with text.
- **Theme:** Default to `prefers-color-scheme`; let the reader choose System, Light, or Dark. Persist only this small preference locally unless account sync is enabled.
- **Motion:** Short, optional card transitions; honor reduced-motion settings. Never make animation necessary to understand navigation.

Use design tokens for colors, spacing, typography, and focus states. Verify contrast in both themes against WCAG 2.2 AA during implementation rather than relying on color names alone.

## Accessibility and responsive behavior

- Meet WCAG 2.2 AA contrast and visible focus requirements.
- Support keyboard previous/next navigation, chapter navigation, and every swipe action.
- Use semantic headings and buttons; announce chapter/card position changes to assistive technology without reading the whole card again.
- Keep browser zoom and text resizing functional; do not clip enlarged text.
- Provide touch targets of at least 44 by 44 CSS pixels for primary reader controls.
- Do not use color alone for sync, import, or completion states.
- Respect reduced motion and system theme settings.
- Test narrow mobile layouts, tablet widths, and desktop; keep reading text at a comfortable maximum line length.

## Review checklist for completing Slice 1

- [x] Confirm the main flows and screen list.
- [x] Confirm the mobile/desktop reader and library layouts.
- [x] Confirm visual direction, system theme behavior, and navigation controls.
- [x] Confirm accessibility requirements before starting implementation.
