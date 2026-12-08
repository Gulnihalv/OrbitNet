using System.Text.RegularExpressions;

namespace OrbitNet.Infrastructure.Indexing.EfDocs;

public static partial class RegionExtractor
{
    // Önce "#region ad" aranır; bulunamazsa "// <ad>" ... "// </ad>" yorum etiketlerine bakılır
    public static string? Extract(string fileContent, string regionName) =>
        ExtractRegion(fileContent, regionName) ?? ExtractTag(fileContent, regionName);

    private static string? ExtractRegion(string fileContent, string regionName)
    {
        using var reader = new StringReader(fileContent);

        var lines = new List<string>();
        var found = false;
        var depth = 0;

        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();

            if (trimmed.StartsWith("#endregion", StringComparison.Ordinal))
            {
                if (found)
                {
                    if (--depth == 0)
                    {
                        break;
                    }

                    continue;
                }
            }
            else if (trimmed.StartsWith("#region", StringComparison.Ordinal))
            {
                if (!found && depth == 0 && trimmed == $"#region {regionName}")
                {
                    found = true;
                    depth = 1;
                    continue;
                }

                if (found)
                {
                    depth++;
                    continue;
                }
            }

            if (found && depth > 0)
            {
                lines.Add(line);
            }
        }

        if (!found || depth != 0)
        {
            return null;
        }

        TrimEmptyEdgeLines(lines);
        return lines.Count > 0 ? Dedent(lines) : null;
    }

    private static string? ExtractTag(string fileContent, string tagName)
    {
        using var reader = new StringReader(fileContent);

        var lines = new List<string>();
        var found = false;

        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();
            var marker = TagMarkerRegex().Match(trimmed);

            if (marker.Success)
            {
                if (marker.Groups["name"].Value == tagName)
                {
                    var isClosing = marker.Groups["close"].Success;
                    if (found && isClosing)
                    {
                        TrimEmptyEdgeLines(lines);
                        return lines.Count > 0 ? Dedent(lines) : null;
                    }

                    found |= !isClosing;
                }

                // İşaret satırları (iç içe olanlar dahil) çıktıya girmez
                continue;
            }

            if (found
                && !trimmed.StartsWith("#region", StringComparison.Ordinal)
                && !trimmed.StartsWith("#endregion", StringComparison.Ordinal))
            {
                lines.Add(line);
            }
        }

        // Açılış ya da kapanış etiketi yok
        return null;
    }

    [GeneratedRegex(@"^//\s*<(?<close>/)?(?<name>[\w.-]+)>$")]
    private static partial Regex TagMarkerRegex();

    public static string? ExtractRange(
        string fileContent,
        int startLine,
        int endLine,
        Action<string>? onWarning = null)
    {
        var lines = fileContent.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length == 0 || startLine < 1 || startLine > endLine || startLine > lines.Length)
        {
            return null;
        }

        var safeEnd = endLine;
        if (endLine > lines.Length)
        {
            onWarning?.Invoke($"Requested endLine ({endLine}) exceeds file line count ({lines.Length}); clamped to {lines.Length}.");
            safeEnd = lines.Length;
        }

        var selectedLines = lines.Skip(startLine - 1).Take(safeEnd - startLine + 1);
        return Dedent(selectedLines);
    }

    private static void TrimEmptyEdgeLines(List<string> lines)
    {
        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0]))
        {
            lines.RemoveAt(0);
        }

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }
    }

    private static string Dedent(IEnumerable<string> lines)
    {
        var lineList = lines.ToList();
        if (lineList.Count == 0)
        {
            return string.Empty;
        }

        var minIndent = int.MaxValue;
        foreach (var line in lineList)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var indent = 0;
            while (indent < line.Length && char.IsWhiteSpace(line[indent]))
            {
                indent++;
            }

            if (indent < minIndent)
            {
                minIndent = indent;
            }
        }

        if (minIndent == int.MaxValue || minIndent == 0)
        {
            return string.Join("\n", lineList);
        }

        var dedented = lineList.Select(line => line.Length > minIndent ? line[minIndent..] : string.Empty);
        return string.Join("\n", dedented);
    }
}