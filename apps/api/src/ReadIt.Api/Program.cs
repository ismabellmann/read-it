using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using ReadIt.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var databaseOptions = DatabaseOptions.FromConfiguration(
    builder.Configuration,
    builder.Environment.ContentRootPath,
    !builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"));

if (databaseOptions.Provider == DatabaseProviderKind.Sqlite)
{
    builder.Services.AddDbContext<SqliteReadItDbContext>(databaseOptions.Configure);
    builder.Services.AddScoped<DbContext>(services => services.GetRequiredService<SqliteReadItDbContext>());
}
else
{
    builder.Services.AddDbContext<PostgreSqlReadItDbContext>(databaseOptions.Configure);
    builder.Services.AddScoped<DbContext>(services => services.GetRequiredService<PostgreSqlReadItDbContext>());
}

var app = builder.Build();

if (args.Contains("--migrate", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<DbContext>();
    await database.Database.MigrateAsync();
    return;
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health/live", () => Results.Ok(new HealthResponse("live")));
app.MapGet(
    "/api/health/ready",
    async Task<IResult> (DbContext database, ILogger<Program> logger, CancellationToken cancellationToken) =>
    {
        try
        {
            if (!await database.Database.CanConnectAsync(cancellationToken))
            {
                return Results.Problem(
                    title: "Not ready",
                    detail: "The configured database is unavailable.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            if ((await database.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
            {
                return Results.Problem(
                    title: "Not ready",
                    detail: "The database schema is not up to date. Run the migration command.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Ok(new HealthResponse("ready"));
        }
        catch (DbException exception)
        {
            logger.LogWarning(
                "Database readiness check failed with {ExceptionType}.",
                exception.GetType().Name);
            return Results.Problem(
                title: "Not ready",
                detail: "The configured database is unavailable.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    });

var webRootPath = app.Environment.WebRootPath;
if (webRootPath is not null && File.Exists(Path.Combine(webRootPath, "index.html")))
{
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await context.Response.SendFileAsync(Path.Combine(webRootPath, "index.html"));
    });
}

await app.RunAsync();

public sealed record HealthResponse(string Status);

public partial class Program { }
