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

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExcessiveNewlinesRegex();

    [GeneratedRegex(@"^\s*(?:\*{3,}|-{3,})\s*$", RegexOptions.Multiline)]
    private static partial Regex ThematicBreakRegex();

    [GeneratedRegex(@"</?nobr\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex NobrTagRegex();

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
        cleaned = CrossReferenceTagRegex().Replace(cleaned, m =>
        {
            var value = m.Groups[1].Value;
            var queryIndex = value.IndexOf('?');
            if (queryIndex != -1)
            {
                value = value[..queryIndex];
            }

            var lastDot = value.LastIndexOf('.');
            return lastDot != -1 ? value[(lastDot + 1)..] : value;
        });

        return string.IsNullOrWhiteSpace(cleaned) ? string.Empty : cleaned;
    }
}