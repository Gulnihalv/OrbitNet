using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Microsoft.Extensions.Logging;
using OrbitNet.Core.Indexing;

namespace OrbitNet.Infrastructure.Indexing.EfDocs;

public sealed class EfDocsLoadStats
{
    public int TotalFilesMatched { get; set; }
    public int DocumentsYielded { get; set; }
    public int CodeReferencesFound { get; set; }
    public int CodeReferencesResolved { get; set; }
    public int CodeReferencesUnresolved { get; set; }
    public int IncludesFound { get; set; }
    public int IncludesResolved { get; set; }
    public int IncludesUnresolved { get; set; }
    public List<string> UnresolvedDetails { get; } = [];
}

public sealed partial class EfDocsDocumentSource: IDocumentSource
{
    private readonly EfDocsOptions _options;
    private readonly ILogger<EfDocsDocumentSource> _logger;

    public EfDocsLoadStats LastRunStats { get; private set; } = new();

    public EfDocsDocumentSource(EfDocsOptions options, ILogger<EfDocsDocumentSource> logger)
    {
        _options = options;
        _logger = logger;
    }

    public async IAsyncEnumerable<SourceDocument> ReadAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        var stats = new EfDocsLoadStats();
        LastRunStats = stats;

        var docsRoot = Path.GetFullPath(_options.DocsRootPath);
        var commitSha = GitCommitReader.ReadCommitSha(_options.RepoRootPath ?? docsRoot) ?? "unknown";

        var matchedPaths = GetMatchedFiles(docsRoot);
        stats.TotalFilesMatched = matchedPaths.Count;

        foreach (var relativePath in matchedPaths)
        {
            ct.ThrowIfCancellationRequested();

            var fullPath = Path.Combine(docsRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            var rawMarkdown = await File.ReadAllTextAsync(fullPath, ct);

            if (string.IsNullOrWhiteSpace(rawMarkdown))
            {
                continue;
            }

            var frontMatter = FrontMatterReader.Read(rawMarkdown);
            var expandedMarkdown = await ExpandReferencesAsync(frontMatter.Body, Path.GetDirectoryName(fullPath)!, relativePath, stats, allowIncludes: true, ct);

            var title = ResolveTitle(frontMatter.Title, expandedMarkdown, relativePath);
            var url = DocsUrlMapper.Map(relativePath, _options.BaseUrl);

            stats.DocumentsYielded++;

            // ilgili bilgileri alıp source document olarak dönüyoruz.
            yield return new SourceDocument(
                Repo: _options.Repo,
                Path: relativePath,
                Url: url,
                Title: title,
                Markdown: expandedMarkdown,
                CommitSha: commitSha,
                Description: frontMatter.Description,
                Product: _options.Product,
                Version: _options.Version);
        }
    }

    // arar ve eşleşen dosyaların listesini döndürür
    private List<string> GetMatchedFiles(string docsRoot)
    {
        var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);
        matcher.AddIncludePatterns(_options.IncludePatterns);
        matcher.AddExcludePatterns(_options.ExcludePatterns);

        var result = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(docsRoot)));

        return result.Files
            .Select(f => f.Path.Replace('\\', '/'))
            .Where(IsInScope)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();
    }

    private bool IsInScope(string relativePath)
    {
        const string whatsNewRoot = "core/what-is-new/";

        return !relativePath.StartsWith(whatsNewRoot, StringComparison.OrdinalIgnoreCase)
            || relativePath.StartsWith($"{whatsNewRoot}{_options.WhatsNewFolder}/", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string> ExpandReferencesAsync(string body, string markdownDir, string relativeDocPath, EfDocsLoadStats stats, bool allowIncludes, CancellationToken ct)
    {
        var sb = new StringBuilder(body.Length);
        using var reader = new StringReader(body);
        var isFirstLine = true;

        while (reader.ReadLine() is { } line)
        {
            if (!isFirstLine)
            {
                sb.Append('\n');
            }

            isFirstLine = false;

            if (line.Contains("[!INCLUDE", StringComparison.OrdinalIgnoreCase))
            {
                await AppendIncludeAsync(sb, line, markdownDir, relativeDocPath, stats, allowIncludes, ct);
                continue;
            }

            if (!CodeReferenceParser.LooksLikeCodeReference(line)) // satır kod refaransı değilse direkt ekleniyor
            {
                sb.Append(line);
                continue;
            }

            stats.CodeReferencesFound++;
            var codeRef = CodeReferenceParser.Parse(line); // kod referansı ayrıştırılıyor

            if (codeRef is null)
            {
                RecordUnresolved(stats, relativeDocPath, line, "Referans söz dizimi ayrıştırılamadı.");
                sb.Append(line);
                continue;
            }

            var resolvedCode = await TryResolveCodeAsync(codeRef, markdownDir, relativeDocPath, ct);
            if (resolvedCode is null)
            {
                RecordUnresolved(stats, relativeDocPath, line, $"Dosya veya bölge çözülemedi: {codeRef.Path}");
                sb.Append(line);
                continue;
            }

            stats.CodeReferencesResolved++;
            var indent = line[..(line.Length - line.TrimStart().Length)];
            
            sb.Append(indent).Append("```").Append(codeRef.Language).Append('\n');
            foreach (var codeLine in resolvedCode.Split('\n'))
            {
                sb.Append(indent).Append(codeLine).Append('\n');
            }
            sb.Append(indent).Append("```");
        }

        return sb.ToString();
    }

    // INCLUDE satırını dosyanın içeriğiyle değiştirir. Çözülemezse satır korunur, loglanır ve sayılır.
    private async Task AppendIncludeAsync(StringBuilder sb, string line, string markdownDir, string relativeDocPath, EfDocsLoadStats stats, bool allowIncludes, CancellationToken ct)
    {
        stats.IncludesFound++;

        var match = IncludeRegex().Match(line);
        var targetPath = match.Success ? ResolveIncludePath(match.Groups["path"].Value, markdownDir) : null;

        if (!allowIncludes || targetPath is null || !File.Exists(targetPath))
        {
            stats.IncludesUnresolved++;
            var detail = $"{relativeDocPath} | INCLUDE çözülemedi | {line.Trim()}";
            stats.UnresolvedDetails.Add(detail);
            LogUnresolvedInclude(detail);
            sb.Append(line);
            return;
        }

        var included = FrontMatterReader.Read(await File.ReadAllTextAsync(targetPath, ct)).Body;

        // İç içe INCLUDE açılmaz (döngü riski); içerikteki kod referansları açılır
        var expanded = await ExpandReferencesAsync(included.Trim('\r', '\n'), Path.GetDirectoryName(targetPath)!, relativeDocPath, stats, allowIncludes: false, ct);

        stats.IncludesResolved++;
        var indent = match.Groups["indent"].Value;
        sb.AppendJoin('\n', expanded.Split('\n').Select(l => indent + l));
    }

    // "~/" doküman kökünü, diğer yollar markdown dosyasının klasörünü temel alır
    private string ResolveIncludePath(string path, string markdownDir) =>
        path.StartsWith("~/", StringComparison.Ordinal)
            ? Path.GetFullPath(Path.Combine(_options.DocsRootPath, path[2..]))
            : Path.GetFullPath(Path.Combine(markdownDir, path));

    [GeneratedRegex(@"^(?<indent>\s*)\[!INCLUDE\s*\[[^\]]*\]\((?<path>[^)]+)\)\]\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex IncludeRegex();

    private async Task<string?> TryResolveCodeAsync(CodeReference codeRef, string markdownDir, string relativeDocPath, CancellationToken ct)
    {
        var targetPath = Path.GetFullPath(Path.Combine(markdownDir, codeRef.Path));
        if (!File.Exists(targetPath))
        {
            return null;
        }

        var fileContent = await File.ReadAllTextAsync(targetPath, ct);

        // Eğer region belirtilmişse, o bölgeyi alıp döndürüyoruz
        if (codeRef.RegionName is not null)
        {
            return RegionExtractor.Extract(fileContent, codeRef.RegionName);
        }

        // Eğer range belirtilmişse, satır aralığını alıp o kısmı döndürüyoruz
        if (codeRef.StartLine.HasValue && codeRef.EndLine.HasValue)
        {
            return RegionExtractor.ExtractRange(
                fileContent,
                codeRef.StartLine.Value,
                codeRef.EndLine.Value,
                warning => LogRangeWarning(relativeDocPath, warning));
        }

        return fileContent.ReplaceLineEndings("\n").TrimEnd('\n');
    }

    private void RecordUnresolved(EfDocsLoadStats stats, string docPath, string line, string reason)
    {
        stats.CodeReferencesUnresolved++;
        var detail = $"{docPath} | {reason} | {line.Trim()}";
        stats.UnresolvedDetails.Add(detail);
        LogUnresolvedCodeReference(detail);
    }

    // Eğer front matter'da title yoksa, markdown içeriğinden başlık satırını veya dosya adını alıyoruz
    private static string ResolveTitle(string? frontMatterTitle, string markdown, string relativePath)
    {
        if (!string.IsNullOrWhiteSpace(frontMatterTitle))
        {
            return frontMatterTitle;
        }

        using var reader = new StringReader(markdown);
        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                return trimmed[2..].Trim();
            }
        }

        return Path.GetFileNameWithoutExtension(relativePath);
    }

    // Logger mesajları

    [LoggerMessage(Level = LogLevel.Warning, Message = "{DocPath}: {Warning}")]
    private partial void LogRangeWarning(string docPath, string warning);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Çözülemeyen kod referansı: {Detail}")]
    private partial void LogUnresolvedCodeReference(string detail);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Çözülemeyen INCLUDE: {Detail}")]
    private partial void LogUnresolvedInclude(string detail);
}