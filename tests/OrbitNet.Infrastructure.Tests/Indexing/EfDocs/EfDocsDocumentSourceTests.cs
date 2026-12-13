using Microsoft.Extensions.Logging.Abstractions;
using OrbitNet.Core.Indexing;
using OrbitNet.Infrastructure.Indexing.EfDocs;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.EfDocs;

public sealed class EfDocsDocumentSourceTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"orbitnet-efdocs-{Guid.NewGuid():N}");
    private readonly string _docsRoot;

    public EfDocsDocumentSourceTests()
    {
        _docsRoot = Path.Combine(_tempRoot, "entity-framework");
        Directory.CreateDirectory(_docsRoot);
    }

    [Fact]
    public async Task ReadAsync_ResolvesSnippetsExcludesIgnoredFilesAndOrdersDeterministically()
    {
        // 1. Sahte .git/HEAD oluştur
        const string expectedSha = "1234567890abcdef1234567890abcdef12345678";
        var gitDir = Directory.CreateDirectory(Path.Combine(_tempRoot, ".git")).FullName;
        File.WriteAllText(Path.Combine(gitDir, "HEAD"), expectedSha);

        // 2. Örnek C# dosyası oluştur (samples/FilterSample.cs)
        WriteFile(Path.Combine(_tempRoot, "samples", "FilterSample.cs"), """
            public class FilterSample
            {
                #region FilterConfiguration
                public void Configure()
                {
                    var active = true;
                }
                #endregion
            }
            """);

        // 3. Dahil edilecek .md dosyaları (sıralama ve index.md testi için)
        WriteFile(Path.Combine(_docsRoot, "core", "modeling", "z-filters.md"), """
            ---
            title: Query Filters - EF Core
            description: Global query filters
            ---

            # Query Filters

            [!code-csharp[Main](../../../samples/FilterSample.cs?name=FilterConfiguration)]

            [!code-csharp[Missing](../../../samples/DoesNotExist.cs?name=Nope)]
            """);

        WriteFile(Path.Combine(_docsRoot, "core", "modeling", "index.md"), """
            # Modeling Overview

            Intro text without front matter.
            """);

        // 4. Hariç tutulacak dosyalar
        WriteFile(Path.Combine(_docsRoot, "core", "modeling", "toc.md"), "# TOC");
        WriteFile(Path.Combine(_docsRoot, "core", "includes", "shared.md"), "Shared include");
        WriteFile(Path.Combine(_docsRoot, "core", "learn-more", "community-standups.md"), "# Community standups");

        var options = new EfDocsOptions
        {
            DocsRootPath = _docsRoot,
            RepoRootPath = _tempRoot
        };

        var source = new EfDocsDocumentSource(options, NullLogger<EfDocsDocumentSource>.Instance);

        var docs = new List<SourceDocument>();
        await foreach (var doc in source.ReadAsync(CancellationToken.None))
        {
            docs.Add(doc);
        }

        // Hariç tutulanlar elenmiş ve alfabetik sıralı gelmiş olmalı
        Assert.Equal(2, docs.Count);
        Assert.Equal("core/modeling/index.md", docs[0].Path);
        Assert.Equal("core/modeling/z-filters.md", docs[1].Path);

        // index.md kontrolü (URL ve fallback başlık)
        var indexDoc = docs[0];
        Assert.Equal("https://learn.microsoft.com/en-us/ef/core/modeling", indexDoc.Url);
        Assert.Equal("Modeling Overview", indexDoc.Title);
        Assert.Equal(expectedSha, indexDoc.CommitSha);
        Assert.Equal("efcore", indexDoc.Product);
        Assert.Equal("net10", indexDoc.Version);

        // z-filters.md kontrolü (Front matter, snippet genişletme ve çözülemeyen referans)
        var filtersDoc = docs[1];
        Assert.Equal("https://learn.microsoft.com/en-us/ef/core/modeling/z-filters", filtersDoc.Url);
        Assert.Equal("Query Filters", filtersDoc.Title);
        Assert.Equal("Global query filters", filtersDoc.Description);
        Assert.Contains("```csharp\npublic void Configure()\n{\n    var active = true;\n}\n```", filtersDoc.Markdown);
        Assert.Contains("[!code-csharp[Missing](../../../samples/DoesNotExist.cs?name=Nope)]", filtersDoc.Markdown);

        // Sayaç kontrolleri
        var stats = source.LastRunStats;
        Assert.Equal(2, stats.TotalFilesMatched);
        Assert.Equal(2, stats.DocumentsYielded);
        Assert.Equal(2, stats.CodeReferencesFound);
        Assert.Equal(1, stats.CodeReferencesResolved);
        Assert.Equal(1, stats.CodeReferencesUnresolved);
        Assert.Single(stats.UnresolvedDetails);
    }

    [Fact]
    public async Task ReadAsync_KeepsIndentationOfReferencesInsideLists()
    {
        WriteFile(Path.Combine(_docsRoot, "core", "Sample.cs"), "if (active)\n{\n    Run();\n}\n");
        WriteFile(Path.Combine(_docsRoot, "core", "steps.md"), "1. Step\n\n   [!code-csharp[Main](Sample.cs)]\n\n2. Next");

        var options = new EfDocsOptions { DocsRootPath = _docsRoot, RepoRootPath = _tempRoot };
        var source = new EfDocsDocumentSource(options, NullLogger<EfDocsDocumentSource>.Instance);

        var docs = new List<SourceDocument>();
        await foreach (var doc in source.ReadAsync(CancellationToken.None))
        {
            docs.Add(doc);
        }

        Assert.Equal(
            "1. Step\n\n   ```csharp\n   if (active)\n   {\n       Run();\n   }\n   ```\n\n2. Next",
            Assert.Single(docs).Markdown);
    }

    [Fact]
    public async Task ReadAsync_KeepsOnlyConfiguredWhatsNewFolder()
    {
        string[] files =
        [
            "core/what-is-new/ef-core-10.0/whatsnew.md",
            "core/what-is-new/ef-core-11.0/whatsnew.md",
            "core/what-is-new/ef-core-9.0/whatsnew.md",
            "core/what-is-new/ef-core-2.1.md",
            "core/what-is-new/index.md",
            "core/querying/filters.md"
        ];

        foreach (var file in files)
        {
            WriteFile(Path.Combine(_docsRoot, file), "# Title");
        }

        var (_, docs) = await ReadAllAsync();

        Assert.Equal(
            ["core/querying/filters.md", "core/what-is-new/ef-core-10.0/whatsnew.md"],
            docs.Select(d => d.Path));
    }

    [Fact]
    public async Task ReadAsync_ExpandsIncludesAndCountsUnresolvedOnes()
    {
        WriteFile(Path.Combine(_docsRoot, "core", "includes", "warning.md"), "---\ntitle: an include file\n---\n> [!WARNING]\n> Text\n");
        WriteFile(
            Path.Combine(_docsRoot, "core", "page.md"),
            "- Item\n\n  [!INCLUDE [w](~/core/includes/warning.md)]\n\n[!INCLUDE [x](includes/missing.md)]");

        var (source, docs) = await ReadAllAsync();

        Assert.Equal(
            "- Item\n\n  > [!WARNING]\n  > Text\n\n[!INCLUDE [x](includes/missing.md)]",
            Assert.Single(docs).Markdown);

        var stats = source.LastRunStats;
        Assert.Equal(2, stats.IncludesFound);
        Assert.Equal(1, stats.IncludesResolved);
        Assert.Equal(1, stats.IncludesUnresolved);
        Assert.Single(stats.UnresolvedDetails);
    }

    private async Task<(EfDocsDocumentSource Source, List<SourceDocument> Docs)> ReadAllAsync()
    {
        var options = new EfDocsOptions { DocsRootPath = _docsRoot, RepoRootPath = _tempRoot };
        var source = new EfDocsDocumentSource(options, NullLogger<EfDocsDocumentSource>.Instance);

        var docs = new List<SourceDocument>();
        await foreach (var doc in source.ReadAsync(CancellationToken.None))
        {
            docs.Add(doc);
        }

        return (source, docs);
    }

    private static void WriteFile(string fullPath, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}