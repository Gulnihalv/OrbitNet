using System.Globalization;
using System.Text;
using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Indexing.EfDocs;
using OrbitNet.Infrastructure.Indexing.Output;

namespace OrbitNet.Infrastructure.Indexing.Reporting;

public static class IndexingReportBuilder
{
    public static IndexingReport Build(IReadOnlyList<ChunkRecord> records, EfDocsLoadStats? sourceStats, string commitSha, int sampleSeed, int sampleSize = 20, int excludedSectionsCount = 0)
    {
        ArgumentNullException.ThrowIfNull(records);

        var totalDocuments = records
            .Select(r => r.Path)
            .Distinct(StringComparer.Ordinal)
            .Count();

        var totalChunks = records.Count;
        var codeChunkCount = records.Count(r =>
            r.ContentType is ContentTypeClassifier.Code or ContentTypeClassifier.Mixed);

        var codeChunkRatio = totalChunks == 0
            ? 0.0
            : Math.Round((double)codeChunkCount / totalChunks, 4);

        var contentTypeCounts = records
            .GroupBy(r => r.ContentType, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        var tokenStats = Percentiles.Calculate(records.Select(r => r.TokenCount));
        var charStats = Percentiles.Calculate(records.Select(r => r.CharCount));

        var largestChunks = records
            .OrderByDescending(r => r.TokenCount)
            .ThenBy(r => r.Id, StringComparer.Ordinal)
            .Take(10)
            .Select(ToSummary)
            .ToArray();

        var smallestChunks = records
            .OrderBy(r => r.TokenCount)
            .ThenBy(r => r.Id, StringComparer.Ordinal)
            .Take(10)
            .Select(ToSummary)
            .ToArray();

        var randomSample = SelectRandomSample(records, sampleSeed, sampleSize);

        return new IndexingReport(
            CommitSha: commitSha,
            GeneratedAtUtc: DateTimeOffset.UtcNow,
            SampleSeed: sampleSeed,
            TotalDocuments: totalDocuments,
            TotalChunks: totalChunks,
            ExcludedSectionsCount: excludedSectionsCount,
            CodeChunkCount: codeChunkCount,
            CodeChunkRatio: codeChunkRatio,
            ContentTypeCounts: contentTypeCounts,
            CodeReferencesFound: sourceStats?.CodeReferencesFound ?? 0,
            CodeReferencesResolved: sourceStats?.CodeReferencesResolved ?? 0,
            CodeReferencesUnresolved: sourceStats?.CodeReferencesUnresolved ?? 0,
            UnresolvedDetails: sourceStats?.UnresolvedDetails ?? [],
            TokenStats: tokenStats,
            CharStats: charStats,
            LargestChunks: largestChunks,
            SmallestChunks: smallestChunks,
            RandomSample: randomSample);
    }

    public static string RenderMarkdown(IndexingReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;

        sb.AppendLine("# Indexing Report");
        sb.AppendLine();

        // Özet tablosu
        sb.AppendLine("## Summary");
        sb.AppendLine();
        sb.AppendLine("| Metric | Value |");
        sb.AppendLine("| --- | --- |");
        sb.AppendLine(inv, $"| Commit SHA | `{report.CommitSha}` |");
        sb.AppendLine(inv, $"| Generated At (UTC) | {report.GeneratedAtUtc:yyyy-MM-dd HH:mm:ss}Z |");
        sb.AppendLine(inv, $"| Sample Seed | {report.SampleSeed} |");
        sb.AppendLine(inv, $"| Total Documents | {report.TotalDocuments} |");
        sb.AppendLine(inv, $"| Total Chunks | {report.TotalChunks} |");
        sb.AppendLine(inv, $"| Excluded Sections | {report.ExcludedSectionsCount} |");
        sb.AppendLine(inv, $"| Code / Mixed Chunks | {report.CodeChunkCount} ({report.CodeChunkRatio * 100:0.0}%) |");

        foreach (var (type, count) in report.ContentTypeCounts)
        {
            sb.AppendLine(inv, $"| Content Type: `{type}` | {count} |");
        }

        sb.AppendLine(inv, $"| Code References Found | {report.CodeReferencesFound} |");
        sb.AppendLine(inv, $"| Code References Resolved | {report.CodeReferencesResolved} |");
        sb.AppendLine(inv, $"| Code References Unresolved | {report.CodeReferencesUnresolved} |");
        sb.AppendLine();

        // Token & Karakter dağılımı
        sb.AppendLine("## Distribution");
        sb.AppendLine();
        sb.AppendLine("| Metric | Min | Median | P90 | Max | Avg |");
        sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: |");
        sb.AppendLine(inv,
            $"| Tokens | {report.TokenStats.Min} | {report.TokenStats.Median:0.0} | {report.TokenStats.P90} | {report.TokenStats.Max} | {report.TokenStats.Average:0.0} |");
        sb.AppendLine(inv,
            $"| Characters | {report.CharStats.Min} | {report.CharStats.Median:0.0} | {report.CharStats.P90} | {report.CharStats.Max} | {report.CharStats.Average:0.0} |");
        sb.AppendLine();

        // Çözülemeyen referanslar
        if (report.UnresolvedDetails.Count > 0)
        {
            sb.AppendLine("## Unresolved Code References");
            sb.AppendLine();
            foreach (var detail in report.UnresolvedDetails)
            {
                sb.AppendLine(inv, $"- {detail}");
            }

            sb.AppendLine();
        }

        // En büyük ve en küçük 10 parça
        AppendChunkSummaryTable(sb, "Largest 10 Chunks", report.LargestChunks);
        AppendChunkSummaryTable(sb, "Smallest 10 Chunks", report.SmallestChunks);

        // Rastgele örneklem
        sb.AppendLine(inv, $"## Random Sample ({report.RandomSample.Count})");
        sb.AppendLine();
        for (var i = 0; i < report.RandomSample.Count; i++)
        {
            var sample = report.RandomSample[i];
            sb.AppendLine(inv, $"### {i + 1}. {sample.HeadingPath}");
            sb.AppendLine();
            sb.AppendLine(inv, $"- **ID:** `{sample.Id}`");
            sb.AppendLine(inv, $"- **Path:** `{sample.Path}`");
            sb.AppendLine(inv, $"- **URL:** {sample.Url}");
            sb.AppendLine(inv, $"- **Type:** `{sample.ContentType}` | **Tokens:** {sample.TokenCount} | **Chars:** {sample.CharCount}");
            sb.AppendLine();
            sb.AppendLine(sample.Content);
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static ChunkSummary ToSummary(ChunkRecord record) =>
        new(
            Id: record.Id,
            Path: record.Path,
            Url: record.Url,
            HeadingPath: record.HeadingPath,
            ContentType: record.ContentType,
            TokenCount: record.TokenCount,
            CharCount: record.CharCount);

    private static ChunkSample[] SelectRandomSample(IReadOnlyList<ChunkRecord> records, int sampleSeed, int sampleSize)
    {
        if (records.Count == 0 || sampleSize <= 0)
        {
            return [];
        }

        var copy = records.ToArray();
        var random = new Random(sampleSeed);

        for (var i = copy.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }

        var count = Math.Min(sampleSize, copy.Length);
        var result = new ChunkSample[count];

        for (var i = 0; i < count; i++)
        {
            var r = copy[i];
            result[i] = new ChunkSample(
                Id: r.Id,
                Path: r.Path,
                Url: r.Url,
                HeadingPath: r.HeadingPath,
                ContentType: r.ContentType,
                TokenCount: r.TokenCount,
                CharCount: r.CharCount,
                Content: r.Content);
        }

        return result;
    }


    private static void AppendChunkSummaryTable(StringBuilder sb, string title, IReadOnlyList<ChunkSummary> chunks)
    {
        var inv = CultureInfo.InvariantCulture;

        sb.AppendLine(inv, $"## {title}");
        sb.AppendLine();
        sb.AppendLine("| # | Tokens | Chars | Type | Heading Path | Path | URL |");
        sb.AppendLine("| ---: | ---: | ---: | --- | --- | --- | --- |");

        for (var i = 0; i < chunks.Count; i++)
        {
            var c = chunks[i];
            var heading = c.HeadingPath.Replace("|", "\\|", StringComparison.Ordinal);
            sb.AppendLine(inv, $"| {i + 1} | {c.TokenCount} | {c.CharCount} | `{c.ContentType}` | {heading} | `{c.Path}` | {c.Url} |");
        }

        sb.AppendLine();
    }
}