using Dreamweaver.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Dreamweaver.Api.Features.Auth;

/// <summary>Removes denylist entries and refresh tokens once they've expired. Runs every hour.</summary>
public sealed partial class TokenCleanupService(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<TokenCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = clock.GetUtcNow();

                var denylist = await db.RevokedAccessTokens.Where(t => t.ExpiresAt < now).ExecuteDeleteAsync(stoppingToken);
                var refresh = await db.RefreshTokens.Where(t => t.ExpiresAt < now).ExecuteDeleteAsync(stoppingToken);
                LogCleaned(logger, denylist, refresh);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogFailed(logger, ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed {Denylist} expired denylist entries and {Refresh} expired refresh tokens")]
    private static partial void LogCleaned(ILogger logger, int denylist, int refresh);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Token cleanup failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
