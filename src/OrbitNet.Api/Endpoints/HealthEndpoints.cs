using Microsoft.Extensions.Options;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Api.Endpoints;

public static partial class HealthEndpoints
{
    public const string ConnectionStringName = "Postgres";

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", CheckAsync).WithName("Health");
        return app;
    }

    private static async Task<IResult> CheckAsync(
        IConfiguration configuration,
        IOptions<RagOptions> rag,
        IRagServiceHealth ragHealth,
        IServiceProvider services,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Results.Problem(
                title: "Postgres bağlantı dizesi tanımlı değil.",
                detail: $"ConnectionStrings:{ConnectionStringName} ayarını user-secrets ile ver (README).",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            LogPostgresFailed(logger, ex);
            return Results.Problem(
                title: "Postgres'e bağlanılamadı.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (rag.Value.Mode != RagMode.Remote)
        {
            return Results.Ok(new HealthResponse("Healthy", "postgres"));
        }

        // Remote modda Python servisi de sağlıklı olmalı ve aynı chunks.jsonl'i kullanmalı.
        var status = await ragHealth.CheckAsync(cancellationToken);
        if (!status.Reachable)
        {
            return Results.Problem(
                title: "Python RAG servisine ulaşılamadı.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var mismatch = await FindChunksMismatchAsync(
            services.GetRequiredService<OrbitNetDbContext>(), status.ChunksSha256, cancellationToken);
        return Results.Ok(mismatch is null
            ? new HealthResponse("Healthy", "postgres", "python")
            : new HealthResponse("Degraded", "postgres", "python", mismatch));
    }

    /// <summary>
    /// Python'un yüklediği chunks.jsonl ile veritabanındaki etkin indeks sürümü aynı dosyadan gelmiyorsa
    /// atıflar bilinmeyen chunkId'ye düşer; bunu önden yakalar. Uyumluysa null.
    /// </summary>
    private static async Task<string?> FindChunksMismatchAsync(
        OrbitNetDbContext db, string? pythonHash, CancellationToken ct)
    {
        string? apiHash;
        try
        {
            var active = await db.IndexVersions.AsNoTracking().Where(v => v.IsActive).OrderByDescending(v => v.Id)
                .FirstOrDefaultAsync(ct);
            if (active is null)
            {
                return "Etkin indeks sürümü yok; chunks.jsonl'i `--import-chunks` ile içe aktar.";
            }

            apiHash = active.Strategy.ValueKind == JsonValueKind.Object
                && active.Strategy.TryGetProperty("chunks_sha256", out var hash)
                    ? hash.GetString()
                    : null;
        }
        catch (NpgsqlException)
        {
            return "İndeks sürümü veritabanından okunamadı.";
        }

        if (string.IsNullOrWhiteSpace(apiHash))
        {
            return "Etkin indeks sürümü chunks.jsonl hash'i taşımıyor; `--import-chunks` ile yeniden içe aktar.";
        }

        if (string.IsNullOrWhiteSpace(pythonHash))
        {
            return "Python servisi /health cevabında chunksSha256 bildirmiyor.";
        }

        return string.Equals(apiHash, pythonHash, StringComparison.OrdinalIgnoreCase)
            ? null
            : $"Python ve veritabanı farklı chunks.jsonl kullanıyor (python: {Short(pythonHash)}, veritabanı: {Short(apiHash)}). "
                + "`--import-chunks`'i yeniden çalıştır ya da Python servisini yeniden başlat.";
    }

    private static string Short(string hash) => hash.Length > 12 ? hash[..12] : hash;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Postgres sağlık kontrolü başarısız.")]
    private static partial void LogPostgresFailed(ILogger logger, Exception exception);

    /// <summary><c>Rag</c> yalnızca Remote modda dolu: durumu gösterilen servis. <c>Message</c> yalnızca "Degraded" iken açıklama taşır.</summary>
    public sealed record HealthResponse(string Status, string Database, string? Rag = null, string? Message = null);
}
