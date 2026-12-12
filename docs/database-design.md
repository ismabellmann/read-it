# Database design

This is the provider-portable relational data model for read-it's ASP.NET Core API. SQLite is the no-service default for a single-host self-hosted install; PostgreSQL is an optional provider, including the existing instance hosted on TrueNAS. The API stores account and sync metadata only; book files and extracted text remain in browser IndexedDB.

Credential-free SQL references are available for [PostgreSQL](./database/schema.sql) and [SQLite](./database/schema.sqlite.sql). They create tables and indexes, not roles or credentials. The API maintains separate EF Core migration sets under `apps/api/src/ReadIt.Infrastructure/Persistence/Migrations/`; those migrations are authoritative over the reference DDL.

## Provider selection and deployment

- Select `Database:Provider` on the server before startup (`Sqlite` by default or `PostgreSql`). Suggested environment name: `Database__Provider`. This is deployment configuration, not a reader-facing setting.
- SQLite stores a database file on a persistent local filesystem and requires no separate service. Do not place a live SQLite database on a network share or use it for multiple API instances.
- PostgreSQL is appropriate when the deployment needs stronger concurrent writes or multiple API instances. The TrueNAS database should only accept connections from the API over a private network with TLS certificate validation.
- Changing providers is not a runtime toggle. Back up the source database, run an explicit data migration, validate it, and then switch the configured provider.
- Do not collect database host/user/password in the reader PWA. SQLite needs no DB password; PostgreSQL credentials must be injected into the server from deployment secrets before it starts.
- A database password cannot be stored only as a hash: the API needs the recoverable secret to authenticate to PostgreSQL. Hashing it would make the connection fail. Provider API tokens are different from the database password and are encrypted in the database with a separate application key.

Keep the entity model portable across providers. Use scaled integers for percentages and typography values, JSON serialized as validated text, and byte arrays for fingerprints. Use provider-specific migrations/DDL for native UUID, timestamp, and binary storage types. Store UTC timestamps in a consistent ISO 8601 format for SQLite. Validate values such as ISBNs in application code instead of provider-specific regular-expression CHECK syntax.

## Data boundaries

| Data | Location | Notes |
| --- | --- | --- |
| Original EPUB, extracted chapters/text, generated cards | Reader device, IndexedDB | Never upload to read-it's API or PostgreSQL. |
| Account and sign-in identity | SQLite or PostgreSQL | Store the user's account and Google OIDC subject, not a Google password or reusable Google token. |
| Book display details and stable fingerprint | SQLite or PostgreSQL | Per-user, minimal metadata for cross-device progress matching; no book contents. |
| Reading locator, percentage, completion | SQLite/PostgreSQL and IndexedDB | Keep current location/percentage separate from explicit completion. |
| Reader defaults and per-book slicing overrides | SQLite/PostgreSQL and IndexedDB | Sync small preferences; derive card boundaries locally instead of storing card text. |
| Optional Hardcover/CWA credentials | SQLite/PostgreSQL as protected ciphertext | Encrypt in the API before persistence; never query or index token values. |

## Tables and relationships

- `users`: read-it account, verified email when supplied by Google, display name, and lifecycle timestamps.
- `auth_identities`: external identity mapping. For Google, `provider_subject` is the stable OIDC `sub`; email is not the account key.
- `reader_preferences`: account-wide defaults for text density, font, size, line height, margins, paragraph preservation, and cards per set.
- `user_books`: one private library record per user and versioned EPUB fingerprint. Store only minimal display metadata such as title, author, ISBN, and language.
- `book_reading_preferences`: optional per-book overrides; null values inherit the account defaults.
- `reading_sessions`: each reading/re-reading session, with a structural locator, progress percentage, revision for optimistic concurrency, and nullable `completed_at`. A partial unique index allows at most one unfinished session per book.
- `provider_connections`: one opt-in provider connection per user/provider. Credentials are stored only as an ASP.NET Data Protection-protected payload.
- `provider_book_links` and `reading_session_provider_links`: map private local books and reading sessions to external book, edition, library-entry, and read-through identifiers.

The SQL scripts generate no identifiers: the application supplies UUIDs. The API sets `updated_at` and increments `revision` when changing a session. Composite foreign keys on provider links ensure a provider connection, local book, and reading session cannot be linked across different books or user accounts. The locator is JSON text for versioned structural data, not for excerpts or text; validate its shape and size in the API.

## Book identity, progress, and slicing

The browser computes a versioned SHA-256 fingerprint from normalized book identifiers/metadata and submits only the digest. A digest is not encryption or guaranteed anonymization; keep it scoped to the owning user and do not expose library lookups publicly. Do not send an EPUB or extracted text to compute the fingerprint on the server.

Progress stores an integer `progress_basis_points` (0–10,000, where 10,000 means 100%) and a structural locator independently of `completed_at`. A value of 100% alone does not complete a book; only the reader's explicit completion action sets `completed_at`. Local progress remains authoritative unless the reader enables a provider and resolves a conflict.

`target_words_per_card` is a layout target rather than a promise to split a paragraph at an exact word count. Font size and margins are stored as scaled integer units, avoiding floating-point differences between providers. The reader lays out the imported text locally, honoring chapter/paragraph boundaries where practical. `cards_per_set` is constrained to 1–10. Per-book settings override account defaults; do not persist generated slide/card text in either database.

Indexes support the expected access paths: case-insensitive email uniqueness, provider-subject identity lookup, per-user library listing and fingerprint matching, active/recent session lookup, and per-user provider connection/link lookup. API credentials are deliberately not indexed. Every API query must be scoped to the authenticated user; do not trust a client-supplied user ID.

## Encryption and secret handling

Hashing and encryption solve different problems:

- Google OIDC is the planned sign-in method, so read-it does not need a password column or custom password-hashing key. If local passwords are added later, use ASP.NET Core Identity's password hasher rather than inventing a scheme.
- A provider token must be recoverable to call that provider, so hashing it would make it unusable. Protect the provider credential payload with ASP.NET Core Data Protection before writing it to `credentials_protected`. Bind the protection purpose to the application, provider, and connection/user; keep the Data Protection key ring outside PostgreSQL.
- Look up a provider connection by `(user_id, provider)`. Never index, log, return to the browser, or store plaintext access/refresh tokens. Use a transaction/row lock or optimistic concurrency when rotating refresh tokens so one refresh token is consumed only once.
- Use TLS with certificate validation between the API and PostgreSQL (for Npgsql, configure `SSL Mode=VerifyFull` with the correct CA/host), restrict PostgreSQL to the API's private network, and use a least-privilege application role. Do not expose the database port publicly.
- Protect PostgreSQL storage and backups at rest on the TrueNAS host. For SQLite, restrict the database file to the API service account and keep it on encrypted persistent storage. App-level encryption is specifically required for provider credentials; it is not a substitute for transport security, storage encryption, access control, or encrypted backups.

For local development, `dotnet user-secrets` is a .NET CLI convenience that writes a plain JSON file outside the repository. It is not encrypted and is not a production vault. Keep local secrets out of `appsettings.json`. In production, inject the PostgreSQL connection string and OAuth secrets from a deployment secret store or protected environment. Persist the Data Protection key ring on protected storage and encrypt its keys with a certificate or key-management service; back it up securely because losing it makes stored provider credentials unreadable. Never store the key-encryption certificate/private key beside the database or commit it.

## Operational notes

- Provision the database and a dedicated application role separately; the SQL reference does not create users, grant broad permissions, or contain a connection string.
- Store the PostgreSQL connection string as a secret. Do not put it in the frontend or return it through an API.
- Encrypt backups, restrict access to them, and test restore of both the database and protected Data Protection key ring.
- Add provider-specific EF Core migrations and integration tests for both SQLite and PostgreSQL before deploying to a self-hosted instance.
