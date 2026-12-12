using Microsoft.AspNetCore.Mvc.Testing;

namespace ReadIt.Api.Tests;

public sealed class ReadItApiFactory : WebApplicationFactory<Program>
{
    private const string EnvironmentKey = "ASPNETCORE_ENVIRONMENT";
    private const string DatabaseProviderKey = "Database__Provider";
    private const string SqlitePathKey = "Database__SqlitePath";
    private const string PostgreSqlConnectionStringKey = "ConnectionStrings__PostgreSql";

    private readonly string _sqlitePath = Path.Combine(
        Path.GetTempPath(),
        $"read-it-test-{Guid.NewGuid():N}.db");
    private readonly Dictionary<string, string?> _originalEnvironment = new()
    {
        [EnvironmentKey] = Environment.GetEnvironmentVariable(EnvironmentKey),
        [DatabaseProviderKey] = Environment.GetEnvironmentVariable(DatabaseProviderKey),
        [SqlitePathKey] = Environment.GetEnvironmentVariable(SqlitePathKey),
        [PostgreSqlConnectionStringKey] = Environment.GetEnvironmentVariable(PostgreSqlConnectionStringKey),
    };

    public ReadItApiFactory(string? provider = null, string? postgresConnectionString = null)
    {
        Environment.SetEnvironmentVariable(EnvironmentKey, "Testing");
        Environment.SetEnvironmentVariable(DatabaseProviderKey, provider ?? "Sqlite");
        Environment.SetEnvironmentVariable(SqlitePathKey, _sqlitePath);
        Environment.SetEnvironmentVariable(PostgreSqlConnectionStringKey, postgresConnectionString);
    }

    public string SqlitePath => _sqlitePath;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(_sqlitePath))
        {
            File.Delete(_sqlitePath);
        }

        if (disposing)
        {
            foreach (var (key, value) in _originalEnvironment)
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
