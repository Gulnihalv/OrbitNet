using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrbitNet.Api.Auth;
using OrbitNet.Api.Endpoints;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Data.Entities;
using OrbitNet.Infrastructure.Fakes;
using OrbitNet.Infrastructure.Rag;

namespace OrbitNet.Api;

internal static partial class DatabaseStartup
{
    /// <summary>Migration'ları, bölüm seed'ini ve geliştirme verisini uygular. Yalnızca Development'ta çağrılır.</summary>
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
        await SeedChaptersAsync(app.Configuration, db, ct);
        await SeedTestUserAsync(db, ct);

        var rag = app.Services.GetRequiredService<IOptions<RagOptions>>().Value.Steps;
        if (IsFake(rag.Retriever) || IsFake(rag.QuizGenerator))
        {
            await FakeIndexSeeder.SeedAsync(db, ct);
        }
    }

    /// <summary>Ayar boşsa derlemeye gömülü content/chapters.json kullanılır.</summary>
    private static async Task SeedChaptersAsync(IConfiguration configuration, OrbitNetDbContext db, CancellationToken ct)
    {
        var path = configuration["Content:ChaptersPath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            await ChapterSeeder.SeedAsync(db, ct);
            return;
        }

        await using var stream = File.OpenRead(path);
        await ChapterSeeder.SeedAsync(db, stream, ct);
    }

    private static bool IsFake(string? step) => string.Equals(step, "Fake", StringComparison.OrdinalIgnoreCase);

    private static async Task SeedTestUserAsync(OrbitNetDbContext db, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.Id == DevAuthenticationHandler.UserId, ct))
        {
            return;
        }

        db.Users.Add(new User
        {
            Id = DevAuthenticationHandler.UserId,
            GithubId = DevAuthenticationHandler.GithubId,
            GithubLogin = DevAuthenticationHandler.Login,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Postgres bağlantı dizesi yok; migration ve seed atlandı.")]
    private static partial void LogMigrationSkipped(ILogger logger);
}
