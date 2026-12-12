using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReadIt.Infrastructure.Persistence;

namespace ReadIt.Api.Tests;

public sealed class HealthEndpointTests
{
    [Fact]
    public async Task Liveness_endpoint_reports_the_process_without_database_details()
    {
        using var factory = new ReadItApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/live");
        var payload = await response.Content.ReadFromJsonAsync<HealthPayload>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("live", payload?.Status);
    }

    [Fact]
    public async Task Unknown_api_routes_return_404_instead_of_the_pwa_shell()
    {
        using var factory = new ReadItApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/not-a-route");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_endpoint_requires_migrations()
    {
        using var factory = new ReadItApiFactory();
        using var client = factory.CreateClient();
        var configuration = factory.Services.GetRequiredService<IConfiguration>();
        Assert.Equal(factory.SqlitePath, configuration["Database:SqlitePath"]);
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DbContext>();

        Assert.NotEmpty(await database.Database.GetPendingMigrationsAsync());

        var response = await client.GetAsync("/api/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("Not ready", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Readiness_endpoint_reports_ready_after_migrations_run()
    {
        using var factory = new ReadItApiFactory();
        using var client = factory.CreateClient();
        await MigrateAsync(factory);
        await MigrateAsync(factory);

        var response = await client.GetAsync("/api/health/ready");
        var payload = await response.Content.ReadFromJsonAsync<HealthPayload>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ready", payload?.Status);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DbContext>();
        var readItDatabase = Assert.IsAssignableFrom<ReadItDbContext>(database);
        Assert.NotEmpty(await database.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await database.Database.GetPendingMigrationsAsync());

        var connection = database.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table'
              AND name NOT LIKE 'sqlite_%'
              AND name NOT IN ('__EFMigrationsHistory', '__EFMigrationsLock')
            """;
        Assert.Equal(9L, Convert.ToInt64(await command.ExecuteScalarAsync()));

        var email = $"Reader-{Guid.NewGuid():N}@example.test";
        readItDatabase.Users.Add(new User { Id = Guid.NewGuid(), Email = email });
        await readItDatabase.SaveChangesAsync();
        readItDatabase.Users.Add(new User { Id = Guid.NewGuid(), Email = email.ToLowerInvariant() });
        await Assert.ThrowsAsync<DbUpdateException>(() => readItDatabase.SaveChangesAsync());
    }

    [PostgreSqlFact]
    public async Task PostgreSql_migrations_create_the_schema_when_a_test_database_is_configured()
    {
        var connectionString = Environment.GetEnvironmentVariable("READIT_TEST_POSTGRESQL_CONNECTION_STRING");

        using var factory = new ReadItApiFactory("PostgreSql", connectionString);
        await MigrateAsync(factory);
        await MigrateAsync(factory);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DbContext>();
        var readItDatabase = Assert.IsAssignableFrom<ReadItDbContext>(database);
        var appliedMigrations = await database.Database.GetAppliedMigrationsAsync();
        Assert.NotEmpty(appliedMigrations);
        Assert.Empty(await database.Database.GetPendingMigrationsAsync());

        var connection = database.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'readit'";
        Assert.Equal(9L, Convert.ToInt64(await command.ExecuteScalarAsync()));

        var email = $"Reader-{Guid.NewGuid():N}@example.test";
        readItDatabase.Users.Add(new User { Id = Guid.NewGuid(), Email = email });
        await readItDatabase.SaveChangesAsync();
        readItDatabase.Users.Add(new User { Id = Guid.NewGuid(), Email = email.ToLowerInvariant() });
        await Assert.ThrowsAsync<DbUpdateException>(() => readItDatabase.SaveChangesAsync());
    }

    private static async Task MigrateAsync(ReadItApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DbContext>();
        await database.Database.MigrateAsync();
    }

    private sealed record HealthPayload(string Status);
}
