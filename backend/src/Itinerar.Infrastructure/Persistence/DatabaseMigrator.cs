using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Itinerar.Infrastructure.Persistence;

/// <summary>
/// Aplică migrările la pornire, înainte ca serverul să primească cereri. Rulează doar dacă
/// Database:MigrateOnStartup e true (Development și teste); în alte medii migrările se aplică explicit.
/// </summary>
internal sealed partial class DatabaseMigrator(IServiceScopeFactory scopeFactory, ILogger<DatabaseMigrator> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ItinerarDbContext>();

        LogMigrating(logger);
        await db.Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Aplic migrările bazei de date.")]
    private static partial void LogMigrating(ILogger logger);
}
