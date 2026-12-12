namespace ReadIt.Infrastructure.Persistence;

public sealed class User
{
    public Guid Id { get; set; }
    public string? Email { get; set; }
    public bool EmailVerified { get; set; }
    public string? DisplayName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DisabledAt { get; set; }
    public ICollection<AuthIdentity> AuthIdentities { get; } = [];
    public ICollection<UserBook> Books { get; } = [];
    public ICollection<ProviderConnection> ProviderConnections { get; } = [];
}

public sealed class AuthIdentity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "google";
    public string ProviderSubject { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastAuthenticatedAt { get; set; }
    public User User { get; set; } = null!;
}

public sealed class ReaderPreference
{
    public Guid UserId { get; set; }
    public int TargetWordsPerCard { get; set; } = 180;
    public short CardsPerSet { get; set; } = 10;
    public string FontFamily { get; set; } = "serif";
    public short FontSizeMilliRem { get; set; } = 1200;
    public short LineHeightHundredths { get; set; } = 160;
    public short MarginInlineMilliRem { get; set; } = 1000;
    public short MarginBlockMilliRem { get; set; } = 1000;
    public bool PreserveParagraphs { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; }
    public User User { get; set; } = null!;
}

public sealed class UserBook
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public short FingerprintVersion { get; set; } = 1;
    public byte[] FingerprintHash { get; set; } = [];
    public string Title { get; set; } = string.Empty;
    public string? AuthorDisplay { get; set; }
    public string? Isbn10 { get; set; }
    public string? Isbn13 { get; set; }
    public string? LanguageCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public User User { get; set; } = null!;
    public BookReadingPreference? ReadingPreference { get; set; }
    public ICollection<ReadingSession> ReadingSessions { get; } = [];
}

public sealed class BookReadingPreference
{
    public Guid UserBookId { get; set; }
    public int? TargetWordsPerCard { get; set; }
    public short? CardsPerSet { get; set; }
    public string? FontFamily { get; set; }
    public short? FontSizeMilliRem { get; set; }
    public short? LineHeightHundredths { get; set; }
    public short? MarginInlineMilliRem { get; set; }
    public short? MarginBlockMilliRem { get; set; }
    public bool? PreserveParagraphs { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public UserBook UserBook { get; set; } = null!;
}

public sealed class ReadingSession
{
    public Guid Id { get; set; }
    public Guid UserBookId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public string LocatorJson { get; set; } = "{}";
    public short ProgressBasisPoints { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public long Revision { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; }
    public UserBook UserBook { get; set; } = null!;
    public ICollection<ReadingSessionProviderLink> ProviderLinks { get; } = [];
}

public sealed class ProviderConnection
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string? ExternalAccountId { get; set; }
    public string RequestedScopesJson { get; set; } = "[]";
    public string CredentialsProtected { get; set; } = string.Empty;
    public short CredentialsFormatVersion { get; set; } = 1;
    public DateTimeOffset? TokenExpiresAt { get; set; }
    public long CredentialRevision { get; set; } = 1;
    public DateTimeOffset ConnectedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? LastSyncedAt { get; set; }
    public User User { get; set; } = null!;
    public ICollection<ProviderBookLink> BookLinks { get; } = [];
}

public sealed class ProviderBookLink
{
    public Guid Id { get; set; }
    public Guid ProviderConnectionId { get; set; }
    public Guid UserId { get; set; }
    public Guid UserBookId { get; set; }
    public string RemoteBookId { get; set; } = string.Empty;
    public string? RemoteEditionId { get; set; }
    public string? RemoteLibraryEntryId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public ProviderConnection ProviderConnection { get; set; } = null!;
    public UserBook UserBook { get; set; } = null!;
    public ICollection<ReadingSessionProviderLink> ReadingSessionLinks { get; } = [];
}

public sealed class ReadingSessionProviderLink
{
    public Guid Id { get; set; }
    public Guid ProviderBookLinkId { get; set; }
    public Guid UserBookId { get; set; }
    public Guid ReadingSessionId { get; set; }
    public string? RemoteReadId { get; set; }
    public DateTimeOffset? LastSyncedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public ProviderBookLink ProviderBookLink { get; set; } = null!;
    public ReadingSession ReadingSession { get; set; } = null!;
}
