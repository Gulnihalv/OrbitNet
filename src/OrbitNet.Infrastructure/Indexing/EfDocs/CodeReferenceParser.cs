using System.Text.RegularExpressions;

namespace OrbitNet.Infrastructure.Indexing.EfDocs;

public sealed record CodeReference(
    string Language,
    string Path,
    string? RegionName = null,
    int? StartLine = null,
    int? EndLine = null);

public static partial class CodeReferenceParser
{
    // Klasik format: [!code-{lang}[{title}]({target})]
    [GeneratedRegex(@"^\[!code-(?<lang>[a-zA-Z0-9_-]+)\[[^\]]*\]\((?<target>[^)]+)\)\]$")]
    private static partial Regex ClassicCodeRegex();

    // Triple colon format: :::code language="{lang}" source="{target}":::
    [GeneratedRegex(@"^:::code\s+language=""(?<lang>[^""]+)""\s+source=""(?<target>[^""]+)""(?:\s+range=""(?<range>[^""]+)"")?\s*:::$")]
    private static partial Regex TripleColonCodeRegex();

    public static bool LooksLikeCodeReference(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.StartsWith("[!code-", StringComparison.Ordinal)
            || trimmed.StartsWith(":::code", StringComparison.Ordinal);
    }

    public static CodeReference? Parse(string line)
    {
        var trimmedLine = line.Trim();

        var match = ClassicCodeRegex().Match(trimmedLine);
        if (!match.Success)
        {
            match = TripleColonCodeRegex().Match(trimmedLine);
        }

        if (!match.Success)
        {
            return null;
        }

        var lang = match.Groups["lang"].Value;
        var target = match.Groups["target"].Value;
        var explicitRange = match.Groups["range"].Success ? match.Groups["range"].Value : null;

        return ParseTarget(lang, target, explicitRange);
    }

    private static CodeReference? ParseTarget(string lang, string target, string? explicitRange)
    {
        string? regionName = null;
        var workingTarget = target;

        // İlk olarak varsa #region kısmı ayrılıyor
        var hashIndex = workingTarget.IndexOf('#');
        if (hashIndex != -1)
        {
            regionName = workingTarget[(hashIndex + 1)..];
            workingTarget = workingTarget[..hashIndex];
        }

        // Sonra varsa ?query kısmı ayrılıyor
        var queryIndex = workingTarget.IndexOf('?');
        string path;
        string? queryRange = null;

        if (queryIndex != -1)
        {
            path = workingTarget[..queryIndex];
            var query = workingTarget[(queryIndex + 1)..];

            regionName ??= GetQueryParam(query, "name");
            queryRange = GetQueryParam(query, "range");
        }
        else
        {
            path = workingTarget;
        }

        var rangeValue = queryRange ?? explicitRange;
        var parsedRange = ParseRange(rangeValue);

        // Range verilmiş ama okunamamışsa dosyanın tamamını almak yerine referans çözülemedi sayılır
        if (rangeValue is not null && parsedRange is null)
        {
            return null;
        }

        return new CodeReference(
            lang,
            path,
            RegionName: regionName,
            StartLine: parsedRange?.startLine,
            EndLine: parsedRange?.endLine);
    
    }

    private static string? GetQueryParam(string query, string paramName)
    {
        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equalsIndex = part.IndexOf('=');
            if (equalsIndex <= 0)
            {
                continue;
            }

            var key = part[..equalsIndex];
            if (key.Equals(paramName, StringComparison.OrdinalIgnoreCase))
            {
                return part[(equalsIndex + 1)..];
            }
        }

        return null;
    }

    private static (int startLine, int endLine)? ParseRange(string? rangeValue)
    {
        if (string.IsNullOrWhiteSpace(rangeValue))
        {
            return null;
        }

        var parts = rangeValue.Split('-', 2);
        if (parts.Length == 1 && int.TryParse(parts[0], out var singleLine)) // eğer range için tek satır verilmişse
        {
            return (singleLine, singleLine);
        }

        if (parts.Length == 2 && int.TryParse(parts[0], out var startLine) && int.TryParse(parts[1], out var endLine)) // range için 2 aralık da verilmişse
        {
            return (startLine, endLine);
        }

        return null;
    }
}