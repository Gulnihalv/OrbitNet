using System.Text.RegularExpressions;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public static partial class MarkdownCleaner
{
    [GeneratedRegex(@"<a\s+(?:name|id)\s*=\s*[""'][^""']*[""']\s*(?:/>|>\s*</a>)", RegexOptions.IgnoreCase)]
    private static partial Regex AnchorTagRegex();

    [GeneratedRegex(@"^\s*#{1,6}\s+\[([^\]]+)\]\(#tab/[^)]+\)\s*$", RegexOptions.Multiline)]
    private static partial Regex TabHeadingRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\(xref:[^)]+\)", RegexOptions.IgnoreCase)]
    private static partial Regex CrossReferenceRegex();

    [GeneratedRegex(@"<xref:([^>]+)>", RegexOptions.IgnoreCase)]
    private static partial Regex CrossReferenceTagRegex();

    [GeneratedRegex(@"(?:\*|%2A)$", RegexOptions.IgnoreCase)]
    private static partial Regex OverloadMarkerRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExcessiveNewlinesRegex();

    [GeneratedRegex(@"^\s*(?:\*{3,}|-{3,})\s*$", RegexOptions.Multiline)]
    private static partial Regex ThematicBreakRegex();

    [GeneratedRegex(@"</?nobr\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex NobrTagRegex();

    [GeneratedRegex(@"\b([A-Za-z_][A-Za-z0-9_]*)(?:%60|`)(\d+)\b")]
    private static partial Regex GenericArityRegex();

    public static string Clean(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        var normalized = markdown.ReplaceLineEndings("\n");
        var lines = normalized.Split('\n');
        var inCodeBlock = false;

        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inCodeBlock = !inCodeBlock;
                continue;
            }

            if (!inCodeBlock)
            {
                lines[i] = CleanProse(lines[i]);
            }
        }

        var result = string.Join("\n", lines);
        return ExcessiveNewlinesRegex().Replace(result, "\n\n").Trim();
    }

    private static string CleanProse(string text)
    {
        var cleaned = AnchorTagRegex().Replace(text, string.Empty);
        cleaned = TabHeadingRegex().Replace(cleaned, "$1:");
        cleaned = ThematicBreakRegex().Replace(cleaned, string.Empty);
        cleaned = CrossReferenceRegex().Replace(cleaned, "$1");
        cleaned = NobrTagRegex().Replace(cleaned, string.Empty);
        cleaned = GenericArityRegex().Replace(cleaned, FormatGenericType);
        cleaned = CrossReferenceTagRegex().Replace(cleaned, m =>
        {
            var value = m.Groups[1].Value;
            var queryIndex = value.IndexOf('?');
            if (queryIndex != -1)
            {
                value = value[..queryIndex];
            }

            var lastDot = value.LastIndexOf('.');
            var name = lastDot != -1 ? value[(lastDot + 1)..] : value;

            // DocFX'te sondaki * (ya da %2A) overload grubunu gösterir; adın parçası değil
            return OverloadMarkerRegex().Replace(name, string.Empty);
        });

        return string.IsNullOrWhiteSpace(cleaned) ? string.Empty : cleaned;
    }

    private static string FormatGenericType(Match match)
    {
        var typeName = match.Groups[1].Value;
        if (!int.TryParse(match.Groups[2].Value, out var arity) || arity <= 0)
        {
            return match.Value;
        }
    
        if (arity == 1)
        {
            return $"{typeName}<T>";
        }
    
        var typeParams = string.Join(", ", Enumerable.Range(1, arity).Select(i => $"T{i}"));
        return $"{typeName}<{typeParams}>";
    }
}