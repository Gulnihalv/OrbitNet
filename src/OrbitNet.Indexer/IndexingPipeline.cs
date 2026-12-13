using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Indexing;
using OrbitNet.Core.Text;
using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Indexing.EfDocs;
using OrbitNet.Infrastructure.Indexing.Output;
using OrbitNet.Infrastructure.Indexing.Reporting;

namespace OrbitNet.Indexer;

public sealed partial class IndexingPipeline
{
    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IDocumentSource _documentSource;
    private readonly IChunker _chunker;
    private readonly ITokenCounter _tokenCounter;
    private readonly IndexingOptions _options;
    private readonly ILogger<IndexingPipeline> _logger;

    public IndexingPipeline(
        IDocumentSource documentSource,
        IChunker chunker,
        ITokenCounter tokenCounter,
        IOptions<IndexingOptions> options,
        ILogger<IndexingPipeline> logger)
    {
        _documentSource = documentSource;
        _chunker = chunker;
        _tokenCounter = tokenCounter;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IndexingReport> RunAsync(CancellationToken ct = default)
    {
        LogPipelineStarting(_logger);

        var records = new List<ChunkRecord>();
        var documentCount = 0;
        var excludedSectionsCount = 0;
        var commitSha = "unknown";

        await foreach (var doc in _documentSource.ReadAsync(ct))
        {
            documentCount++;
            if (commitSha == "unknown" && !string.IsNullOrWhiteSpace(doc.CommitSha))
            {
                commitSha = doc.CommitSha;
            }

            foreach (var draft in _chunker.Chunk(doc))
            {
                var chunkUrl = ChunkUrlBuilder.Build(
                    doc.Url,
                    draft.SectionAnchor,
                    draft.HeadingPath,
                    doc.Title);

                var chunkId = ChunkIdGenerator.Generate(doc.Path, draft.SectionAnchor, draft.PartIndex);

                var textForEmbedding = string.IsNullOrWhiteSpace(draft.HeadingPath)
                    ? draft.Content
                    : $"{draft.HeadingPath}\n\n{draft.Content}";

                records.Add(new ChunkRecord
                {
                    Id = chunkId,
                    ContentHash = ChunkIdGenerator.ComputeContentHash(textForEmbedding),
                    Repo = doc.Repo,
                    Path = doc.Path,
                    Url = chunkUrl,
                    Title = doc.Title,
                    HeadingPath = draft.HeadingPath,
                    SectionAnchor = draft.SectionAnchor,
                    Ordinal = draft.Ordinal,
                    ContentType = draft.ContentType,
                    Product = doc.Product,
                    Version = doc.Version,
                    CommitSha = doc.CommitSha,
                    Content = draft.Content,
                    TokenCount = _tokenCounter.CountTokens(textForEmbedding),
                    CharCount = draft.Content.Length
                });
            }

            if (_chunker is DocfxMarkdownChunker docfxChunker)
            {
                excludedSectionsCount += docfxChunker.LastDocumentExcludedCount;
            }
        }

        var chunksPath = Path.Combine(_options.OutputDirectory, _options.ChunksFileName);
        await JsonlChunkWriter.WriteAsync(chunksPath, records, ct);
        LogChunksWritten(_logger, documentCount, records.Count, chunksPath);

        var sourceStats = _documentSource is EfDocsDocumentSource efDocs
            ? efDocs.LastRunStats
            : null;

        var report = IndexingReportBuilder.Build(
            records,
            sourceStats,
            commitSha,
            _options.SampleSeed,
            _options.SampleSize,
            excludedSectionsCount);

        var shortCommit = commitSha.Length > 7 ? commitSha[..7] : commitSha;
        var timestamp = report.GeneratedAtUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var reportDir = Path.Combine(_options.OutputDirectory, "reports", $"{shortCommit}-{timestamp}");
        Directory.CreateDirectory(reportDir);

        var reportMdPath = Path.Combine(reportDir, "report.md");
        var reportJsonPath = Path.Combine(reportDir, "report.json");

        await File.WriteAllTextAsync(reportMdPath, IndexingReportBuilder.RenderMarkdown(report), Utf8WithoutBom, ct);
        await File.WriteAllTextAsync(reportJsonPath, JsonSerializer.Serialize(report, ReportJsonOptions), Utf8WithoutBom, ct);

        LogReportsWritten(_logger, reportDir);
        return report;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "İndeksleme hattı başlatılıyor...")]
    private static partial void LogPipelineStarting(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "{DocumentCount} dokümandan {ChunkCount} parça üretildi → {ChunksPath}")]
    private static partial void LogChunksWritten(ILogger logger, int documentCount, int chunkCount, string chunksPath);

    [LoggerMessage(Level = LogLevel.Information, Message = "Raporlar yazıldı → {ReportDir}")]
    private static partial void LogReportsWritten(ILogger logger, string reportDir);
}