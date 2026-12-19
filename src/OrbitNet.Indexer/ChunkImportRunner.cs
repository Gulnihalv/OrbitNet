using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Indexing.Import;

namespace OrbitNet.Indexer;

/// <summary><c>--import-chunks</c> modu: parçalama yapmadan chunks.jsonl'i Postgres'e yazar.</summary>
public static partial class ChunkImportRunner
{
    public static async Task<int> RunAsync(IHost host, CancellationToken ct)
    {
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(ChunkImportRunner));
        var indexing = host.Services.GetRequiredService<IOptions<IndexingOptions>>().Value;
        var path = Path.Combine(indexing.OutputDirectory, indexing.ChunksFileName);

        try
        {
            await using var scope = host.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OrbitNetDbContext>();
            var result = await ChunkImporter.ImportAsync(db, path, ct);
            LogImported(logger, path, result.IndexVersionId, result.VersionCreated ? "yeni" : "mevcut", result.Documents, result.Chunks);
            return 0;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or DbUpdateException or Npgsql.NpgsqlException)
        {
            LogFailed(logger, ex, path);
            return 1;
        }
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "{Path} içe aktarıldı: indeks sürümü {Version} ({State}), {Documents} doküman, {Chunks} parça.")]
    private static partial void LogImported(ILogger logger, string path, int version, string state, int documents, int chunks);

    [LoggerMessage(Level = LogLevel.Error, Message = "Parça içe aktarımı başarısız: {Path}")]
    private static partial void LogFailed(ILogger logger, Exception exception, string path);
}
