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
    public string? Product { get; init; } = "ef-core";
    public string? Version { get; init; }

    public string[] IncludePatterns { get; init; } = ["core/**/*.md"];

    public string[] ExcludePatterns { get; init; } =
    [
        "**/includes/**",
        "**/toc.md",
        "**/TOC.md"
    ];
}