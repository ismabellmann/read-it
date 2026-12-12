using Microsoft.Extensions.Configuration;
using ReadIt.Infrastructure.Persistence;

namespace ReadIt.Api.Tests;

public sealed class DatabaseOptionsTests
{
    [Fact]
    public void Defaults_to_sqlite_under_the_api_content_root()
    {
        var configuration = new ConfigurationBuilder().Build();

        var options = DatabaseOptions.FromConfiguration(configuration, "/app", requireValidatedPostgreSqlTls: true);

        Assert.Equal(DatabaseProviderKind.Sqlite, options.Provider);
        Assert.Equal(Path.Combine("/app", "data", "readit.db"), options.SqlitePath);
    }

    [Fact]
    public void Rejects_unknown_database_providers()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "MySql",
        });

        var exception = Assert.Throws<InvalidOperationException>(
            () => DatabaseOptions.FromConfiguration(configuration, "/app", requireValidatedPostgreSqlTls: true));

        Assert.Contains("Supported values are Sqlite and PostgreSql", exception.Message);
    }

    [Fact]
    public void Requires_a_connection_string_for_postgresql()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "PostgreSql",
        });

        var exception = Assert.Throws<InvalidOperationException>(
            () => DatabaseOptions.FromConfiguration(configuration, "/app", requireValidatedPostgreSqlTls: false));

        Assert.Contains("ConnectionStrings:PostgreSql is required", exception.Message);
    }

    [Fact]
    public void Production_postgresql_requires_full_certificate_validation()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "PostgreSql",
            ["ConnectionStrings:PostgreSql"] = "Host=localhost;Database=readit;Username=readit;SSL Mode=Disable",
        });

        var exception = Assert.Throws<InvalidOperationException>(
            () => DatabaseOptions.FromConfiguration(configuration, "/app", requireValidatedPostgreSqlTls: true));

        Assert.Contains("SSL Mode=VerifyFull", exception.Message);
    }

    private static IConfiguration Configuration(IDictionary<string, string?> settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
}
