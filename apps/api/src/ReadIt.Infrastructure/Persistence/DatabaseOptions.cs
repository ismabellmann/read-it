using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ReadIt.Infrastructure.Persistence;

public enum DatabaseProviderKind
{
    Sqlite,
    PostgreSql,
}

public sealed record DatabaseOptions(
    DatabaseProviderKind Provider,
    string SqlitePath,
    string? PostgreSqlConnectionString)
{
    public static DatabaseOptions FromConfiguration(
        IConfiguration configuration,
        string contentRootPath,
        bool requireValidatedPostgreSqlTls)
    {
        var providerSetting = configuration["Database:Provider"] ?? "Sqlite";
        if (providerSetting.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var configuredPath = configuration["Database:SqlitePath"];
            if (configuredPath is not null && string.IsNullOrWhiteSpace(configuredPath))
            {
                throw new InvalidOperationException("Database:SqlitePath must not be empty.");
            }

            var path = configuredPath ?? Path.Combine(contentRootPath, "data", "readit.db");
            return new DatabaseOptions(
                DatabaseProviderKind.Sqlite,
                Path.GetFullPath(path, contentRootPath),
                null);
        }

        if (providerSetting.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase))
        {
            var configuredConnectionString = configuration.GetConnectionString("PostgreSql");
            if (string.IsNullOrWhiteSpace(configuredConnectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:PostgreSql is required when Database:Provider is PostgreSql.");
            }

            NpgsqlConnectionStringBuilder connection;
            try
            {
                connection = new NpgsqlConnectionStringBuilder(configuredConnectionString);
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException("ConnectionStrings:PostgreSql is invalid.");
            }

            if (requireValidatedPostgreSqlTls &&
                connection.SslMode != SslMode.VerifyFull)
            {
                throw new InvalidOperationException(
                    "Production PostgreSQL connections must use SSL Mode=VerifyFull with server certificate validation.");
            }

            return new DatabaseOptions(
                DatabaseProviderKind.PostgreSql,
                string.Empty,
                connection.ConnectionString);
        }

        throw new InvalidOperationException(
            $"Database:Provider '{providerSetting}' is invalid. Supported values are Sqlite and PostgreSql.");
    }

    public void Configure(DbContextOptionsBuilder options)
    {
        var migrationsAssembly = typeof(ReadItDbContext).Assembly.GetName().Name!;
        if (Provider == DatabaseProviderKind.Sqlite)
        {
            var directory = Path.GetDirectoryName(SqlitePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = SqlitePath,
                ForeignKeys = true,
            }.ConnectionString;

            options.UseSqlite(connectionString, provider => provider.MigrationsAssembly(migrationsAssembly));
            return;
        }

        options.UseNpgsql(
            PostgreSqlConnectionString!,
            provider => provider.MigrationsAssembly(migrationsAssembly));
    }
}
