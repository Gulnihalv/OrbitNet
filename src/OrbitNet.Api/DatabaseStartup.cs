using Microsoft.EntityFrameworkCore;
using OrbitNet.Api.Endpoints;
using OrbitNet.Infrastructure.Data;

namespace OrbitNet.Api;

internal static partial class DatabaseStartup
{
    /// <summary>Migration'ları ve bölüm seed'ini uygular. Yalnızca Development'ta çağrılır.</summary>
    public static async Task MigrateAndSeedDatabaseAsync(this WebApplication app, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString(HealthEndpoints.ConnectionStringName)))
        {
            LogMigrationSkipped(app.Logger);
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
        await db.Database.MigrateAsync(ct);
        await ChapterSeeder.SeedAsync(db, ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Postgres bağlantı dizesi yok; migration ve seed atlandı.")]
    private static partial void LogMigrationSkipped(ILogger logger);
}
