namespace ReadIt.Api.Tests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("READIT_TEST_POSTGRESQL_CONNECTION_STRING")))
        {
            Skip = "Set READIT_TEST_POSTGRESQL_CONNECTION_STRING to run PostgreSQL integration tests.";
        }
    }
}
