using System.Text.RegularExpressions;
using OrbitNet.Core.Indexing;
using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Text;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class DocfxMarkdownChunkerTests
{
    private readonly DocfxMarkdownChunker _chunker = new(new ChunkingOptions { ShortIntroThreshold = 200 }, new ApproximateTokenCounter());

    [Fact]
    public void Chunk_ComplexDocfxDocument_ProducesCleanOrderedChunksWithoutSplittingCodeBlocks()
    {
        const string markdown = """
            # Entity Properties

            Short intro with [DbContext](xref:Microsoft.EntityFrameworkCore.DbContext).

            <a name="column-types"></a>

            ## Column data types

            Configure column types using either approach:

            # [Fluent API](#tab/fluent-api)

            ```csharp
            modelBuilder.Entity<Blog>()
                .Property(b => b.Url)
                .HasColumnType("varchar(200)");
            ```

            # [Data Annotations](#tab/data-annotations)

            ```csharp
            [Column(TypeName = "varchar(200)")]
            public string Url { get; set; }
            ```

            ***

            ## Maximum length

            Restricts the maximum length of string and byte array properties.
            """;

        var doc = CreateDocument("core/modeling/entity-properties.md", markdown);

        var chunks = _chunker.Chunk(doc).ToList();

        Assert.Equal(2, chunks.Count);

        // Ordinal sırası kesintisiz 0, 1 olmalı
        Assert.Equal(0, chunks[0].Ordinal);
        Assert.Equal(1, chunks[1].Ordinal);

        // İlk parça: kısa H1 girişi birleşmiş, açık anchor okunmuş, etiketler temizlenmiş
        Assert.Equal("Entity Properties > Column data types", chunks[0].HeadingPath);
        Assert.Equal("column-types", chunks[0].SectionAnchor);
        Assert.Equal(ContentTypeClassifier.Mixed, chunks[0].ContentType);
        Assert.Contains("Short intro with DbContext.", chunks[0].Content);
        Assert.Contains("Fluent API:", chunks[0].Content);
        Assert.Contains("Data Annotations:", chunks[0].Content);
        Assert.DoesNotContain("<a name=", chunks[0].Content);
        Assert.DoesNotContain("#tab/", chunks[0].Content);
        Assert.DoesNotContain("xref:", chunks[0].Content);

        // İkinci parça: sadece metin
        Assert.Equal("Entity Properties > Maximum length", chunks[1].HeadingPath);
        Assert.Equal("maximum-length", chunks[1].SectionAnchor);
        Assert.Equal(ContentTypeClassifier.Text, chunks[1].ContentType);

        AssertNoBrokenCodeFences(chunks);
    }

    [Theory]
    [InlineData("managing.md")]
    [InlineData("whatsnew.md")]
    [InlineData("many-to-many.md")]
    public void Chunk_FixtureFiles_SatisfiesStructuralInvariants(string fixtureFileName)
    {
        var fixturePath = Path.Combine(
            AppContext.BaseDirectory,
            "Indexing",
            "Chunking",
            "Fixtures",
            fixtureFileName);

        Assert.True(File.Exists(fixturePath), $"Fixture dosyası bulunamadı: {fixturePath}");

        var markdown = File.ReadAllText(fixturePath);
        var doc = CreateDocument($"fixtures/{fixtureFileName}", markdown);

        var chunks = _chunker.Chunk(doc).ToList();

        Assert.NotEmpty(chunks);

        // 1. Ordinal 0..N-1 kesintisiz artmalı
        for (var i = 0; i < chunks.Count; i++)
        {
            Assert.Equal(i, chunks[i].Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(chunks[i].Content));
            Assert.DoesNotContain("<a name=", chunks[i].Content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("#tab/", chunks[i].Content, StringComparison.OrdinalIgnoreCase);
        }

        // 2. Hiçbir kod bloğu ortadan bölünmemiş olmalı (her parçada çift sayıda ``` olmalı)
        AssertNoBrokenCodeFences(chunks);
    }

    [Fact]
    public void Chunk_ExcludedHeading_SkipsSectionAndSubsectionsAndCountsThem()
    {
        // Kısa giriş birleştirmesine takılmaması için eşikten (200) uzun gövde
        var longBody = new string('x', 250);
        var markdown = $"""
            ## Overview

            Kept content.

            ## See also

            {longBody}

            ### Related articles

            Excluded child content.

            ## Usage

            Also kept content.
            """;

        var chunks = _chunker.Chunk(CreateDocument("core/overview.md", markdown)).ToList();

        Assert.Equal(["Overview", "Usage"], chunks.Select(c => c.HeadingPath));
        Assert.Equal([0, 1], chunks.Select(c => c.Ordinal));
        Assert.Equal(2, _chunker.LastDocumentExcludedCount);

        // Sayaç her dokümanda sıfırlanmalı
        _ = _chunker.Chunk(CreateDocument("core/other.md", "## Overview\n\nContent.")).ToList();
        Assert.Equal(0, _chunker.LastDocumentExcludedCount);
    }

    [Fact]
    public void Chunk_ShortSectionBeforeExcludedSubsection_KeepsParentContent()
    {
        const string markdown = """
            ## Usage

            Call SaveChanges to persist the data.

            ### See also

            Excluded content.
            """;

        var chunks = _chunker.Chunk(CreateDocument("core/usage.md", markdown)).ToList();

        var chunk = Assert.Single(chunks);
        Assert.Equal("Usage", chunk.HeadingPath);
        Assert.Contains("Call SaveChanges to persist the data.", chunk.Content);
        Assert.DoesNotContain("Excluded content.", chunk.Content);
    }

    private static void AssertNoBrokenCodeFences(IEnumerable<ChunkDraft> chunks)
    {
        foreach (var chunk in chunks)
        {
            var fenceCount = Regex.Count(chunk.Content, @"^\s*```", RegexOptions.Multiline);
            Assert.True(
                fenceCount % 2 == 0,
                $"Kod bloğu bölünmüş! Ordinal={chunk.Ordinal}, HeadingPath='{chunk.HeadingPath}', FenceCount={fenceCount}");
        }
    }

    [Fact]
    public void Chunk_LongPreambleBeforeFirstHeading_UsesDocumentTitleAsHeadingPath()
    {
        var longPreamble = new string('x', 250);
        var markdown = $"""
            {longPreamble}
    
            # First Heading
    
            Body text.
            """;
    
        var doc = CreateDocument("core/overview.md", markdown);
    
        var chunks = _chunker.Chunk(doc).ToList();
    
        Assert.Equal(2, chunks.Count);
        Assert.Equal("Test Document", chunks[0].HeadingPath);
        Assert.Equal("First Heading", chunks[1].HeadingPath);
    }

    private static SourceDocument CreateDocument(string path, string markdown) => new(
        Repo: "dotnet/EntityFramework.Docs",
        Path: path,
        Url: $"https://learn.microsoft.com/en-us/ef/{path}",
        Title: "Test Document",
        Markdown: markdown,
        CommitSha: "test-sha",
        Description: null,
        Product: "ef-core",
        Version: "10.0");
}