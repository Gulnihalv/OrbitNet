namespace OrbitNet.Infrastructure.Indexing.EfDocs;

public sealed class EfDocsOptions
{
    public const string SectionName = "EfDocs";

    /// <summary>entity-framework/ klasörünün diskteki tam yolu.</summary>
    public required string DocsRootPath { get; init; }

    /// <summary>Git repo kökü. Boş bırakılırsa DocsRootPath'ten yukarı doğru .git aranır.</summary>
    public string? RepoRootPath { get; init; }

    public string Repo { get; init; } = "dotnet/EntityFramework.Docs";
    public string BaseUrl { get; init; } = "https://learn.microsoft.com/en-us/ef";
    public string? Product { get; init; } = "efcore";
    /// <summary>API isteğindeki "version" ile aynı olmalı; retrieval bu değere göre süzer.</summary>
    public string? Version { get; init; } = "net10";

    /// <summary>
    /// core/what-is-new altında alınan tek sürüm klasörü; diğer her şey (eski sürümler, önizlemeler, genel sayfalar) atlanır.
    /// Glob hariç tutmaları "biri dışında hepsi" diyemediği için ayrı bir süzgeçtir.
    /// </summary>
    public string WhatsNewFolder { get; init; } = "ef-core-10.0";

    public string[] IncludePatterns { get; init; } = ["core/**/*.md"];

    public string[] ExcludePatterns { get; init; } =
    [
        "**/includes/**",
        "**/toc.md",
        "**/TOC.md",
        // Video ve bağlantı listesi; dokümantasyon değil
        "core/learn-more/community-standups.md"
    ];
}