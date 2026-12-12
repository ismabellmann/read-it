using Microsoft.EntityFrameworkCore;

namespace ReadIt.Infrastructure.Persistence;

public abstract class ReadItDbContext(DbContextOptions options) : DbContext(options)
{
    protected abstract string? Schema { get; }
    protected abstract bool UsesSqliteDefaults { get; }

    public DbSet<User> Users => Set<User>();
    public DbSet<AuthIdentity> AuthIdentities => Set<AuthIdentity>();
    public DbSet<ReaderPreference> ReaderPreferences => Set<ReaderPreference>();
    public DbSet<UserBook> UserBooks => Set<UserBook>();
    public DbSet<BookReadingPreference> BookReadingPreferences => Set<BookReadingPreference>();
    public DbSet<ReadingSession> ReadingSessions => Set<ReadingSession>();
    public DbSet<ProviderConnection> ProviderConnections => Set<ProviderConnection>();
    public DbSet<ProviderBookLink> ProviderBookLinks => Set<ProviderBookLink>();
    public DbSet<ReadingSessionProviderLink> ReadingSessionProviderLinks => Set<ReadingSessionProviderLink>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var timestampDefault = UsesSqliteDefaults
            ? "strftime('%Y-%m-%dT%H:%M:%fZ', 'now')"
            : "now()";

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users", Schema, table =>
            {
                table.HasCheckConstraint("ck_users_email_length", "email IS NULL OR length(email) <= 320");
                table.HasCheckConstraint("ck_users_display_name_length", "display_name IS NULL OR length(display_name) <= 100");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(320);
            entity.Property(x => x.EmailVerified).HasColumnName("email_verified").HasDefaultValue(false);
            entity.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(100);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.DisabledAt).HasColumnName("disabled_at");
            entity.HasMany(x => x.AuthIdentities).WithOne(x => x.User).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Books).WithOne(x => x.User).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.ProviderConnections).WithOne(x => x.User).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuthIdentity>(entity =>
        {
            entity.ToTable("auth_identities", Schema, table =>
            {
                table.HasCheckConstraint("ck_auth_identities_provider", "provider = 'google'");
                table.HasCheckConstraint("ck_auth_identities_subject_length", "length(provider_subject) BETWEEN 1 AND 255");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(32);
            entity.Property(x => x.ProviderSubject).HasColumnName("provider_subject").HasMaxLength(255);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.LastAuthenticatedAt).HasColumnName("last_authenticated_at");
            entity.HasIndex(x => new { x.Provider, x.ProviderSubject }).IsUnique().HasDatabaseName("uq_auth_identities_provider_subject");
            entity.HasIndex(x => x.UserId).HasDatabaseName("ix_auth_identities_user_id");
        });

        modelBuilder.Entity<ReaderPreference>(entity =>
        {
            entity.ToTable("reader_preferences", Schema, table =>
            {
                table.HasCheckConstraint("ck_reader_preferences_target_words", "target_words_per_card BETWEEN 30 AND 1200");
                table.HasCheckConstraint("ck_reader_preferences_cards_per_set", "cards_per_set BETWEEN 1 AND 10");
                table.HasCheckConstraint("ck_reader_preferences_font_family", "length(font_family) BETWEEN 1 AND 80");
                table.HasCheckConstraint("ck_reader_preferences_font_size", "font_size_milli_rem BETWEEN 750 AND 3000");
                table.HasCheckConstraint("ck_reader_preferences_line_height", "line_height_hundredths BETWEEN 100 AND 250");
                table.HasCheckConstraint("ck_reader_preferences_margin_inline", "margin_inline_milli_rem BETWEEN 0 AND 4000");
                table.HasCheckConstraint("ck_reader_preferences_margin_block", "margin_block_milli_rem BETWEEN 0 AND 4000");
            });
            entity.HasKey(x => x.UserId);
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.TargetWordsPerCard).HasColumnName("target_words_per_card").HasDefaultValue(180);
            entity.Property(x => x.CardsPerSet).HasColumnName("cards_per_set").HasDefaultValue((short)10);
            entity.Property(x => x.FontFamily).HasColumnName("font_family").HasMaxLength(80).HasDefaultValue("serif");
            entity.Property(x => x.FontSizeMilliRem).HasColumnName("font_size_milli_rem").HasDefaultValue((short)1200);
            entity.Property(x => x.LineHeightHundredths).HasColumnName("line_height_hundredths").HasDefaultValue((short)160);
            entity.Property(x => x.MarginInlineMilliRem).HasColumnName("margin_inline_milli_rem").HasDefaultValue((short)1000);
            entity.Property(x => x.MarginBlockMilliRem).HasColumnName("margin_block_milli_rem").HasDefaultValue((short)1000);
            entity.Property(x => x.PreserveParagraphs).HasColumnName("preserve_paragraphs").HasDefaultValue(true);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.HasOne(x => x.User).WithOne().HasForeignKey<ReaderPreference>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserBook>(entity =>
        {
            entity.ToTable("user_books", Schema, table =>
            {
                table.HasCheckConstraint("ck_user_books_fingerprint_version", "fingerprint_version > 0");
                table.HasCheckConstraint("ck_user_books_fingerprint_hash", UsesSqliteDefaults
                    ? "length(fingerprint_hash) = 32"
                    : "octet_length(fingerprint_hash) = 32");
                table.HasCheckConstraint("ck_user_books_title_length", "length(title) BETWEEN 1 AND 512");
                table.HasCheckConstraint("ck_user_books_isbn_10", "isbn_10 IS NULL OR length(isbn_10) = 10");
                table.HasCheckConstraint("ck_user_books_isbn_13", "isbn_13 IS NULL OR length(isbn_13) = 13");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.FingerprintVersion).HasColumnName("fingerprint_version").HasDefaultValue((short)1);
            entity.Property(x => x.FingerprintHash).HasColumnName("fingerprint_hash");
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(512);
            entity.Property(x => x.AuthorDisplay).HasColumnName("author_display");
            entity.Property(x => x.Isbn10).HasColumnName("isbn_10").HasMaxLength(10);
            entity.Property(x => x.Isbn13).HasColumnName("isbn_13").HasMaxLength(13);
            entity.Property(x => x.LanguageCode).HasColumnName("language_code").HasMaxLength(35);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.HasIndex(x => new { x.UserId, x.FingerprintVersion, x.FingerprintHash }).IsUnique().HasDatabaseName("uq_user_books_fingerprint");
            entity.HasIndex(x => new { x.Id, x.UserId }).IsUnique().HasDatabaseName("uq_user_books_id_user");
            entity.HasIndex(x => new { x.UserId, x.UpdatedAt }).HasDatabaseName("ix_user_books_user_updated");
        });

        modelBuilder.Entity<BookReadingPreference>(entity =>
        {
            entity.ToTable("book_reading_preferences", Schema, table =>
            {
                table.HasCheckConstraint("ck_book_preferences_target_words", "target_words_per_card IS NULL OR target_words_per_card BETWEEN 30 AND 1200");
                table.HasCheckConstraint("ck_book_preferences_cards_per_set", "cards_per_set IS NULL OR cards_per_set BETWEEN 1 AND 10");
                table.HasCheckConstraint("ck_book_preferences_font_family", "font_family IS NULL OR length(font_family) BETWEEN 1 AND 80");
                table.HasCheckConstraint("ck_book_preferences_font_size", "font_size_milli_rem IS NULL OR font_size_milli_rem BETWEEN 750 AND 3000");
                table.HasCheckConstraint("ck_book_preferences_line_height", "line_height_hundredths IS NULL OR line_height_hundredths BETWEEN 100 AND 250");
                table.HasCheckConstraint("ck_book_preferences_margin_inline", "margin_inline_milli_rem IS NULL OR margin_inline_milli_rem BETWEEN 0 AND 4000");
                table.HasCheckConstraint("ck_book_preferences_margin_block", "margin_block_milli_rem IS NULL OR margin_block_milli_rem BETWEEN 0 AND 4000");
            });
            entity.HasKey(x => x.UserBookId);
            entity.Property(x => x.UserBookId).HasColumnName("user_book_id");
            entity.Property(x => x.TargetWordsPerCard).HasColumnName("target_words_per_card");
            entity.Property(x => x.CardsPerSet).HasColumnName("cards_per_set");
            entity.Property(x => x.FontFamily).HasColumnName("font_family").HasMaxLength(80);
            entity.Property(x => x.FontSizeMilliRem).HasColumnName("font_size_milli_rem");
            entity.Property(x => x.LineHeightHundredths).HasColumnName("line_height_hundredths");
            entity.Property(x => x.MarginInlineMilliRem).HasColumnName("margin_inline_milli_rem");
            entity.Property(x => x.MarginBlockMilliRem).HasColumnName("margin_block_milli_rem");
            entity.Property(x => x.PreserveParagraphs).HasColumnName("preserve_paragraphs");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.HasOne(x => x.UserBook).WithOne(x => x.ReadingPreference).HasForeignKey<BookReadingPreference>(x => x.UserBookId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReadingSession>(entity =>
        {
            entity.ToTable("reading_sessions", Schema, table =>
            {
                table.HasCheckConstraint("ck_reading_sessions_locator_length", "length(locator_json) <= 8192");
                table.HasCheckConstraint("ck_reading_sessions_progress", "progress_basis_points BETWEEN 0 AND 10000");
                table.HasCheckConstraint("ck_reading_sessions_revision", "revision > 0");
                table.HasCheckConstraint("ck_reading_sessions_completion_time", "completed_at IS NULL OR completed_at >= started_at");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserBookId).HasColumnName("user_book_id");
            entity.Property(x => x.StartedAt).HasColumnName("started_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.LocatorJson).HasColumnName("locator_json").HasDefaultValue("{}").HasMaxLength(8192);
            entity.Property(x => x.ProgressBasisPoints).HasColumnName("progress_basis_points").HasDefaultValue((short)0);
            entity.Property(x => x.CompletedAt).HasColumnName("completed_at");
            entity.Property(x => x.Revision).HasColumnName("revision").HasDefaultValue(1L);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.HasIndex(x => new { x.Id, x.UserBookId }).IsUnique().HasDatabaseName("uq_reading_sessions_id_book");
            entity.HasIndex(x => x.UserBookId).HasDatabaseName("ux_reading_sessions_one_active_per_book").IsUnique().HasFilter("completed_at IS NULL");
            entity.HasIndex(x => new { x.UserBookId, x.StartedAt }).HasDatabaseName("ix_reading_sessions_book_started");
            entity.HasOne(x => x.UserBook).WithMany(x => x.ReadingSessions).HasForeignKey(x => x.UserBookId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProviderConnection>(entity =>
        {
            entity.ToTable("provider_connections", Schema, table =>
            {
                table.HasCheckConstraint("ck_provider_connections_provider", "provider IN ('hardcover', 'cwa')");
                table.HasCheckConstraint("ck_provider_connections_scopes_length", "length(requested_scopes_json) <= 2048");
                table.HasCheckConstraint("ck_provider_connections_format_version", "credentials_format_version > 0");
                table.HasCheckConstraint("ck_provider_connections_revision", "credential_revision > 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(32);
            entity.Property(x => x.ExternalAccountId).HasColumnName("external_account_id");
            entity.Property(x => x.RequestedScopesJson).HasColumnName("requested_scopes_json").HasDefaultValue("[]").HasMaxLength(2048);
            entity.Property(x => x.CredentialsProtected).HasColumnName("credentials_protected");
            entity.Property(x => x.CredentialsFormatVersion).HasColumnName("credentials_format_version").HasDefaultValue((short)1);
            entity.Property(x => x.TokenExpiresAt).HasColumnName("token_expires_at");
            entity.Property(x => x.CredentialRevision).HasColumnName("credential_revision").HasDefaultValue(1L);
            entity.Property(x => x.ConnectedAt).HasColumnName("connected_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.LastSyncedAt).HasColumnName("last_synced_at");
            entity.HasIndex(x => new { x.UserId, x.Provider }).IsUnique().HasDatabaseName("uq_provider_connections_user_provider");
            entity.HasIndex(x => new { x.Id, x.UserId }).IsUnique().HasDatabaseName("uq_provider_connections_id_user");
        });

        modelBuilder.Entity<ProviderBookLink>(entity =>
        {
            entity.ToTable("provider_book_links", Schema);
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ProviderConnectionId).HasColumnName("provider_connection_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.UserBookId).HasColumnName("user_book_id");
            entity.Property(x => x.RemoteBookId).HasColumnName("remote_book_id");
            entity.Property(x => x.RemoteEditionId).HasColumnName("remote_edition_id");
            entity.Property(x => x.RemoteLibraryEntryId).HasColumnName("remote_library_entry_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql(timestampDefault);
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.HasIndex(x => new { x.ProviderConnectionId, x.UserBookId }).IsUnique().HasDatabaseName("uq_provider_book_links_connection_book");
            entity.HasIndex(x => new { x.Id, x.UserBookId }).IsUnique().HasDatabaseName("uq_provider_book_links_id_book");
            entity.HasIndex(x => x.UserBookId).HasDatabaseName("ix_provider_book_links_user_book");
            entity.HasOne(x => x.ProviderConnection).WithMany(x => x.BookLinks).HasForeignKey(x => new { x.ProviderConnectionId, x.UserId }).HasPrincipalKey(x => new { x.Id, x.UserId }).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.UserBook).WithMany().HasForeignKey(x => new { x.UserBookId, x.UserId }).HasPrincipalKey(x => new { x.Id, x.UserId }).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReadingSessionProviderLink>(entity =>
        {
            entity.ToTable("reading_session_provider_links", Schema);
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ProviderBookLinkId).HasColumnName("provider_book_link_id");
            entity.Property(x => x.UserBookId).HasColumnName("user_book_id");
            entity.Property(x => x.ReadingSessionId).HasColumnName("reading_session_id");
            entity.Property(x => x.RemoteReadId).HasColumnName("remote_read_id");
            entity.Property(x => x.LastSyncedAt).HasColumnName("last_synced_at");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql(timestampDefault);
            entity.HasIndex(x => new { x.ProviderBookLinkId, x.ReadingSessionId }).IsUnique().HasDatabaseName("uq_reading_session_provider_links_session");
            entity.HasIndex(x => x.ReadingSessionId).HasDatabaseName("ix_session_provider_links_session");
            entity.HasOne(x => x.ProviderBookLink).WithMany(x => x.ReadingSessionLinks).HasForeignKey(x => new { x.ProviderBookLinkId, x.UserBookId }).HasPrincipalKey(x => new { x.Id, x.UserBookId }).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.ReadingSession).WithMany(x => x.ProviderLinks).HasForeignKey(x => new { x.ReadingSessionId, x.UserBookId }).HasPrincipalKey(x => new { x.Id, x.UserBookId }).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

public sealed class SqliteReadItDbContext(DbContextOptions<SqliteReadItDbContext> options)
    : ReadItDbContext(options)
{
    protected override string? Schema => null;
    protected override bool UsesSqliteDefaults => true;
}

public sealed class PostgreSqlReadItDbContext(DbContextOptions<PostgreSqlReadItDbContext> options)
    : ReadItDbContext(options)
{
    protected override string? Schema => "readit";
    protected override bool UsesSqliteDefaults => false;
}
