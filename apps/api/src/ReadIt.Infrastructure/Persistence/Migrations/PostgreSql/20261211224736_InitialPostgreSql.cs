using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReadIt.Infrastructure.Persistence.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class InitialPostgreSql : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "readit");

            migrationBuilder.CreateTable(
                name: "users",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    email_verified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    disabled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.CheckConstraint("ck_users_display_name_length", "display_name IS NULL OR length(display_name) <= 100");
                    table.CheckConstraint("ck_users_email_length", "email IS NULL OR length(email) <= 320");
                });

            migrationBuilder.CreateTable(
                name: "auth_identities",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    provider_subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    last_authenticated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auth_identities", x => x.id);
                    table.CheckConstraint("ck_auth_identities_provider", "provider = 'google'");
                    table.CheckConstraint("ck_auth_identities_subject_length", "length(provider_subject) BETWEEN 1 AND 255");
                    table.ForeignKey(
                        name: "FK_auth_identities_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "readit",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "provider_connections",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    external_account_id = table.Column<string>(type: "text", nullable: true),
                    requested_scopes_json = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false, defaultValue: "[]"),
                    credentials_protected = table.Column<string>(type: "text", nullable: false),
                    credentials_format_version = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    token_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    credential_revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    connected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    last_synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_connections", x => x.id);
                    table.UniqueConstraint("AK_provider_connections_id_user_id", x => new { x.id, x.user_id });
                    table.CheckConstraint("ck_provider_connections_format_version", "credentials_format_version > 0");
                    table.CheckConstraint("ck_provider_connections_provider", "provider IN ('hardcover', 'cwa')");
                    table.CheckConstraint("ck_provider_connections_revision", "credential_revision > 0");
                    table.CheckConstraint("ck_provider_connections_scopes_length", "length(requested_scopes_json) <= 2048");
                    table.ForeignKey(
                        name: "FK_provider_connections_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "readit",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reader_preferences",
                schema: "readit",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_words_per_card = table.Column<int>(type: "integer", nullable: false, defaultValue: 180),
                    cards_per_set = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)10),
                    font_family = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false, defaultValue: "serif"),
                    font_size_milli_rem = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1200),
                    line_height_hundredths = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)160),
                    margin_inline_milli_rem = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1000),
                    margin_block_milli_rem = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1000),
                    preserve_paragraphs = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reader_preferences", x => x.user_id);
                    table.CheckConstraint("ck_reader_preferences_cards_per_set", "cards_per_set BETWEEN 1 AND 10");
                    table.CheckConstraint("ck_reader_preferences_font_family", "length(font_family) BETWEEN 1 AND 80");
                    table.CheckConstraint("ck_reader_preferences_font_size", "font_size_milli_rem BETWEEN 750 AND 3000");
                    table.CheckConstraint("ck_reader_preferences_line_height", "line_height_hundredths BETWEEN 100 AND 250");
                    table.CheckConstraint("ck_reader_preferences_margin_block", "margin_block_milli_rem BETWEEN 0 AND 4000");
                    table.CheckConstraint("ck_reader_preferences_margin_inline", "margin_inline_milli_rem BETWEEN 0 AND 4000");
                    table.CheckConstraint("ck_reader_preferences_target_words", "target_words_per_card BETWEEN 30 AND 1200");
                    table.ForeignKey(
                        name: "FK_reader_preferences_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "readit",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_books",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fingerprint_version = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    fingerprint_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    title = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    author_display = table.Column<string>(type: "text", nullable: true),
                    isbn_10 = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    isbn_13 = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: true),
                    language_code = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_books", x => x.id);
                    table.UniqueConstraint("AK_user_books_id_user_id", x => new { x.id, x.user_id });
                    table.CheckConstraint("ck_user_books_fingerprint_hash", "octet_length(fingerprint_hash) = 32");
                    table.CheckConstraint("ck_user_books_fingerprint_version", "fingerprint_version > 0");
                    table.CheckConstraint("ck_user_books_isbn_10", "isbn_10 IS NULL OR length(isbn_10) = 10");
                    table.CheckConstraint("ck_user_books_isbn_13", "isbn_13 IS NULL OR length(isbn_13) = 13");
                    table.CheckConstraint("ck_user_books_title_length", "length(title) BETWEEN 1 AND 512");
                    table.ForeignKey(
                        name: "FK_user_books_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "readit",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "book_reading_preferences",
                schema: "readit",
                columns: table => new
                {
                    user_book_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_words_per_card = table.Column<int>(type: "integer", nullable: true),
                    cards_per_set = table.Column<short>(type: "smallint", nullable: true),
                    font_family = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    font_size_milli_rem = table.Column<short>(type: "smallint", nullable: true),
                    line_height_hundredths = table.Column<short>(type: "smallint", nullable: true),
                    margin_inline_milli_rem = table.Column<short>(type: "smallint", nullable: true),
                    margin_block_milli_rem = table.Column<short>(type: "smallint", nullable: true),
                    preserve_paragraphs = table.Column<bool>(type: "boolean", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_book_reading_preferences", x => x.user_book_id);
                    table.CheckConstraint("ck_book_preferences_cards_per_set", "cards_per_set IS NULL OR cards_per_set BETWEEN 1 AND 10");
                    table.CheckConstraint("ck_book_preferences_font_family", "font_family IS NULL OR length(font_family) BETWEEN 1 AND 80");
                    table.CheckConstraint("ck_book_preferences_font_size", "font_size_milli_rem IS NULL OR font_size_milli_rem BETWEEN 750 AND 3000");
                    table.CheckConstraint("ck_book_preferences_line_height", "line_height_hundredths IS NULL OR line_height_hundredths BETWEEN 100 AND 250");
                    table.CheckConstraint("ck_book_preferences_margin_block", "margin_block_milli_rem IS NULL OR margin_block_milli_rem BETWEEN 0 AND 4000");
                    table.CheckConstraint("ck_book_preferences_margin_inline", "margin_inline_milli_rem IS NULL OR margin_inline_milli_rem BETWEEN 0 AND 4000");
                    table.CheckConstraint("ck_book_preferences_target_words", "target_words_per_card IS NULL OR target_words_per_card BETWEEN 30 AND 1200");
                    table.ForeignKey(
                        name: "FK_book_reading_preferences_user_books_user_book_id",
                        column: x => x.user_book_id,
                        principalSchema: "readit",
                        principalTable: "user_books",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "provider_book_links",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_connection_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_book_id = table.Column<Guid>(type: "uuid", nullable: false),
                    remote_book_id = table.Column<string>(type: "text", nullable: false),
                    remote_edition_id = table.Column<string>(type: "text", nullable: true),
                    remote_library_entry_id = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_book_links", x => x.id);
                    table.UniqueConstraint("AK_provider_book_links_id_user_book_id", x => new { x.id, x.user_book_id });
                    table.ForeignKey(
                        name: "FK_provider_book_links_provider_connections_provider_connectio~",
                        columns: x => new { x.provider_connection_id, x.user_id },
                        principalSchema: "readit",
                        principalTable: "provider_connections",
                        principalColumns: new[] { "id", "user_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_provider_book_links_user_books_user_book_id_user_id",
                        columns: x => new { x.user_book_id, x.user_id },
                        principalSchema: "readit",
                        principalTable: "user_books",
                        principalColumns: new[] { "id", "user_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reading_sessions",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_book_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    locator_json = table.Column<string>(type: "character varying(8192)", maxLength: 8192, nullable: false, defaultValue: "{}"),
                    progress_basis_points = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reading_sessions", x => x.id);
                    table.UniqueConstraint("AK_reading_sessions_id_user_book_id", x => new { x.id, x.user_book_id });
                    table.CheckConstraint("ck_reading_sessions_completion_time", "completed_at IS NULL OR completed_at >= started_at");
                    table.CheckConstraint("ck_reading_sessions_locator_length", "length(locator_json) <= 8192");
                    table.CheckConstraint("ck_reading_sessions_progress", "progress_basis_points BETWEEN 0 AND 10000");
                    table.CheckConstraint("ck_reading_sessions_revision", "revision > 0");
                    table.ForeignKey(
                        name: "FK_reading_sessions_user_books_user_book_id",
                        column: x => x.user_book_id,
                        principalSchema: "readit",
                        principalTable: "user_books",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reading_session_provider_links",
                schema: "readit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_book_link_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_book_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reading_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    remote_read_id = table.Column<string>(type: "text", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reading_session_provider_links", x => x.id);
                    table.ForeignKey(
                        name: "FK_reading_session_provider_links_provider_book_links_provider~",
                        columns: x => new { x.provider_book_link_id, x.user_book_id },
                        principalSchema: "readit",
                        principalTable: "provider_book_links",
                        principalColumns: new[] { "id", "user_book_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_reading_session_provider_links_reading_sessions_reading_ses~",
                        columns: x => new { x.reading_session_id, x.user_book_id },
                        principalSchema: "readit",
                        principalTable: "reading_sessions",
                        principalColumns: new[] { "id", "user_book_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_auth_identities_user_id",
                schema: "readit",
                table: "auth_identities",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "uq_auth_identities_provider_subject",
                schema: "readit",
                table: "auth_identities",
                columns: new[] { "provider", "provider_subject" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_provider_book_links_provider_connection_id_user_id",
                schema: "readit",
                table: "provider_book_links",
                columns: new[] { "provider_connection_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_provider_book_links_user_book",
                schema: "readit",
                table: "provider_book_links",
                column: "user_book_id");

            migrationBuilder.CreateIndex(
                name: "IX_provider_book_links_user_book_id_user_id",
                schema: "readit",
                table: "provider_book_links",
                columns: new[] { "user_book_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "uq_provider_book_links_connection_book",
                schema: "readit",
                table: "provider_book_links",
                columns: new[] { "provider_connection_id", "user_book_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_provider_book_links_id_book",
                schema: "readit",
                table: "provider_book_links",
                columns: new[] { "id", "user_book_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_provider_connections_id_user",
                schema: "readit",
                table: "provider_connections",
                columns: new[] { "id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_provider_connections_user_provider",
                schema: "readit",
                table: "provider_connections",
                columns: new[] { "user_id", "provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reading_session_provider_links_provider_book_link_id_user_b~",
                schema: "readit",
                table: "reading_session_provider_links",
                columns: new[] { "provider_book_link_id", "user_book_id" });

            migrationBuilder.CreateIndex(
                name: "IX_reading_session_provider_links_reading_session_id_user_book~",
                schema: "readit",
                table: "reading_session_provider_links",
                columns: new[] { "reading_session_id", "user_book_id" });

            migrationBuilder.CreateIndex(
                name: "ix_session_provider_links_session",
                schema: "readit",
                table: "reading_session_provider_links",
                column: "reading_session_id");

            migrationBuilder.CreateIndex(
                name: "uq_reading_session_provider_links_session",
                schema: "readit",
                table: "reading_session_provider_links",
                columns: new[] { "provider_book_link_id", "reading_session_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reading_sessions_book_started",
                schema: "readit",
                table: "reading_sessions",
                columns: new[] { "user_book_id", "started_at" });

            migrationBuilder.CreateIndex(
                name: "uq_reading_sessions_id_book",
                schema: "readit",
                table: "reading_sessions",
                columns: new[] { "id", "user_book_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_reading_sessions_one_active_per_book",
                schema: "readit",
                table: "reading_sessions",
                column: "user_book_id",
                unique: true,
                filter: "completed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_user_books_user_updated",
                schema: "readit",
                table: "user_books",
                columns: new[] { "user_id", "updated_at" });

            migrationBuilder.CreateIndex(
                name: "uq_user_books_fingerprint",
                schema: "readit",
                table: "user_books",
                columns: new[] { "user_id", "fingerprint_version", "fingerprint_hash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_user_books_id_user",
                schema: "readit",
                table: "user_books",
                columns: new[] { "id", "user_id" },
                unique: true);

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_users_email_lower ON readit.users (lower(email)) WHERE email IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auth_identities",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "book_reading_preferences",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "reader_preferences",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "reading_session_provider_links",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "provider_book_links",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "reading_sessions",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "provider_connections",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "user_books",
                schema: "readit");

            migrationBuilder.DropTable(
                name: "users",
                schema: "readit");
        }
    }
}
