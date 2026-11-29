using Dreamweaver.Api.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dreamweaver.Api.Data;

public sealed class DatabaseOptions
{
    public const string Section = "Database";

    /// <summary>Apply pending migrations when the API starts (on in Docker, off for local dev).</summary>
    public bool MigrateOnStartup { get; set; }
}

/// <summary>Runs once at startup: optional migrations, then seeding if the database is empty.</summary>
public static partial class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, bool forceSeed, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AppDbContext>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (forceSeed || provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
        {
            LogMigrating(logger);
            await db.Database.MigrateAsync(cancellationToken);
        }

        var seedOptions = provider.GetRequiredService<IOptions<SeedOptions>>().Value;
        if (!forceSeed && !seedOptions.Enabled)
        {
            return;
        }

        if (await db.Users.AnyAsync(cancellationToken))
        {
            LogSeedSkipped(logger);
            return;
        }

        LogSeeding(logger);
        await provider.GetRequiredService<DatabaseSeeder>().SeedAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying database migrations")]
    private static partial void LogMigrating(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database already has users, skipping seed data")]
    private static partial void LogSeedSkipped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeding demo data")]
    private static partial void LogSeeding(ILogger logger);
}
