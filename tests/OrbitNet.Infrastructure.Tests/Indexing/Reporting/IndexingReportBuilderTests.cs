using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Indexing.Output;
using OrbitNet.Infrastructure.Indexing.Reporting;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Reporting;

public sealed class IndexingReportBuilderTests
{
    private static List<ChunkRecord> CreateRecords(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new ChunkRecord
            {
                Id = $"id-{i:D3}",
                ContentHash = "hash-1",
                Repo = "dotnet/EntityFramework.Docs",
                Path = $"core/doc-{(i % 3) + 1}.md",
                Url = $"https://learn.microsoft.com/en-us/ef/core/doc#sec-{i}",
                Title = $"Doc {i}",
                HeadingPath = $"Doc > Section {i}",
                SectionAnchor = $"sec-{i}",
                Ordinal = i - 1,
                ContentType = i % 3 == 0 ? ContentTypeClassifier.Code
                    : i % 2 == 0 ? ContentTypeClassifier.Mixed
                    : ContentTypeClassifier.Text,
                Product = "ef-core",
                Version = "10.0",
                CommitSha = "abc1234",
                Content = new string('x', i * 10),
                TokenCount = i * 5,
                CharCount = i * 10
            })
            .ToList();

    [Fact]
    public void Build_SameSampleSeed_SelectsIdenticalRandomSample()
    {
        var records = CreateRecords(30);

        var report1 = IndexingReportBuilder.Build(records, sourceStats: null, commitSha: "abc1234", sampleSeed: 42, sampleSize: 20);
        var report2 = IndexingReportBuilder.Build(records, sourceStats: null, commitSha: "abc1234", sampleSeed: 42, sampleSize: 20);

        Assert.Equal(20, report1.RandomSample.Count);
        Assert.Equal(
            report1.RandomSample.Select(s => s.Id),
            report2.RandomSample.Select(s => s.Id));
    }

    [Fact]
    public void Build_OrdersLargestAndSmallestTenCorrectly()
    {
        var records = CreateRecords(25);

        var report = IndexingReportBuilder.Build(records, sourceStats: null, commitSha: "abc1234", sampleSeed: 42);

        Assert.Equal(10, report.LargestChunks.Count);
        Assert.Equal(10, report.SmallestChunks.Count);

        // En büyük 10: 25*5=125 .. 16*5=80
        Assert.Equal(125, report.LargestChunks[0].TokenCount);
        Assert.Equal(80, report.LargestChunks[^1].TokenCount);

        // En küçük 10: 1*5=5 .. 10*5=50
        Assert.Equal(5, report.SmallestChunks[0].TokenCount);
        Assert.Equal(50, report.SmallestChunks[^1].TokenCount);

        Assert.Equal(3, report.TotalDocuments);
        Assert.Equal(25, report.TotalChunks);
    }

    [Fact]
    public void RenderMarkdown_ContainsCoreSectionsAndMetrics()
    {
        var records = CreateRecords(5);
        var report = IndexingReportBuilder.Build(records, sourceStats: null, commitSha: "abc1234", sampleSeed: 7, sampleSize: 3);

        var markdown = IndexingReportBuilder.RenderMarkdown(report);

        Assert.Contains("# Indexing Report", markdown);
        Assert.Contains("## Summary", markdown);
        Assert.Contains("## Distribution", markdown);
        Assert.Contains("## Largest 10 Chunks", markdown);
        Assert.Contains("## Smallest 10 Chunks", markdown);
        Assert.Contains("## Random Sample (3)", markdown);
        Assert.Contains("`abc1234`", markdown);
    }
}