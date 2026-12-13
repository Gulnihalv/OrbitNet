using OrbitNet.Core.Text;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

/// <summary>
/// Üst token sınırını aşan bölümleri kod bloklarını bozmadan ve büyük tabloların başlık satırlarını koruyarak alt parçalara böler
/// </summary>
public static class SectionSplitter
{
    public static List<Section> Split(IReadOnlyList<Section> sections, int? maxChunkTokens, ITokenCounter tokenCounter)
    {
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(tokenCounter);

        if (maxChunkTokens is null or <= 0 || sections.Count == 0)
        {
            return [.. sections];
        }

        var limit = maxChunkTokens.Value;
        var result = new List<Section>(sections.Count);

        foreach (var section in sections)
        {
            var headingPrefix = section.HeadingPath.Count > 0 ? string.Join(" > ", section.HeadingPath) : string.Empty;

            if (CountTokens(headingPrefix, section.RawMarkdown, tokenCounter) <= limit)
            {
                result.Add(section);
                continue;
            }

            result.AddRange(SplitSection(section, headingPrefix, limit, tokenCounter));
        }

        return result;
    }

    private static IEnumerable<Section> SplitSection(Section section, string headingPrefix, int maxChunkTokens, ITokenCounter tokenCounter)
    {
        var rawBlocks = ExtractAtomicBlocks(section.RawMarkdown);
        if (rawBlocks.Count == 0)
        {
            yield return section;
            yield break;
        }

        // Tek başına sınırı aşan büyük tabloları satır bazlı alt tablolara böl
        var expandedBlocks = new List<string>(rawBlocks.Count);
        foreach (var block in rawBlocks)
        {
            if (IsMarkdownTable(block) && CountTokens(headingPrefix, block, tokenCounter) > maxChunkTokens)
            {
                expandedBlocks.AddRange(SplitTable(block, headingPrefix, maxChunkTokens, tokenCounter));
            }
            else
            {
                expandedBlocks.Add(block);
            }
        }

        // Açıklama/etiket bloğunu hemen ardından gelen kod bloğuyla tek birim yap
        var blocks = PairProseWithFollowingCode(expandedBlocks);

        // Açgözlü paketleme (greedy packing): kod blokları asla bölünmez
        var currentBlocks = new List<string>();

        foreach (var block in blocks)
        {
            if (currentBlocks.Count == 0)
            {
                currentBlocks.Add(block);
                continue;
            }

            var candidate = string.Join("\n\n", currentBlocks) + "\n\n" + block;
            if (CountTokens(headingPrefix, candidate, tokenCounter) <= maxChunkTokens)
            {
                currentBlocks.Add(block);
            }
            else
            {
                yield return section with { RawMarkdown = string.Join("\n\n", currentBlocks) };
                currentBlocks.Clear();
                currentBlocks.Add(block);
            }
        }

        if (currentBlocks.Count > 0)
        {
            yield return section with { RawMarkdown = string.Join("\n\n", currentBlocks) };
        }
    }

    private static List<string> PairProseWithFollowingCode(List<string> blocks)
    {
        var paired = new List<string>(blocks.Count);

        foreach (var block in blocks)
        {
            if (IsCodeBlock(block) && paired.Count > 0 && !IsCodeBlock(paired[^1]) && !IsMarkdownTable(paired[^1]))
            {
                paired[^1] = $"{paired[^1]}\n\n{block}";
            }
            else
            {
                paired.Add(block);
            }
        }

        return paired;
    }

    private static bool IsCodeBlock(string block) =>
        block.TrimStart().StartsWith("```", StringComparison.Ordinal);

    private static List<string> ExtractAtomicBlocks(string markdown)
    {
        var blocks = new List<string>();
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return blocks;
        }

        var lines = markdown.ReplaceLineEndings("\n").Split('\n');
        var current = new List<string>();
        var inCodeBlock = false;
        var inTable = false;

        void Flush()
        {
            if (current.Count == 0)
            {
                return;
            }

            var text = string.Join("\n", current).Trim();
            if (!string.IsNullOrEmpty(text))
            {
                blocks.Add(text);
            }

            current.Clear();
        }

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            // Kod bloğu sınırı (```)
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                if (!inCodeBlock)
                {
                    if (inTable)
                    {
                        Flush();
                        inTable = false;
                    }
                    else if (current.Count > 0)
                    {
                        Flush();
                    }

                    inCodeBlock = true;
                    current.Add(line);
                }
                else
                {
                    current.Add(line);
                    Flush();
                    inCodeBlock = false;
                }

                continue;
            }

            if (inCodeBlock)
            {
                current.Add(line);
                continue;
            }

            // Tablo satırı (| ile başlayan ardışık satırlar)
            var isTableLine = trimmed.StartsWith('|');
            if (isTableLine)
            {
                if (!inTable && current.Count > 0)
                {
                    Flush();
                }

                inTable = true;
                current.Add(line);
                continue;
            }

            if (inTable)
            {
                Flush();
                inTable = false;
            }

            // Boş satır normal blokları ayırır
            if (trimmed.Length == 0)
            {
                Flush();
                continue;
            }

            current.Add(line);
        }

        Flush();
        return blocks;
    }

    private static bool IsMarkdownTable(string block)
    {
        var lines = block.Split('\n');
        if (lines.Length < 3)
        {
            return false;
        }
    
        return lines[0].Contains('|', StringComparison.Ordinal) && IsTableSeparatorLine(lines[1]);
    }
    
    private static bool IsTableSeparatorLine(string line)
    {
        var trimmed = line.Trim();
        if (!trimmed.Contains('|', StringComparison.Ordinal) || !trimmed.Contains('-', StringComparison.Ordinal))
        {
            return false;
        }
    
        foreach (var ch in trimmed)
        {
            if (ch is not ('|' or '-' or ':' or ' ' or '\t'))
            {
                return false;
            }
        }
    
        return true;
    }

    private static List<string> SplitTable(
        string tableBlock,
        string headingPrefix,
        int maxChunkTokens,
        ITokenCounter tokenCounter)
    {
        var lines = tableBlock.Split('\n');
        var header = $"{lines[0]}\n{lines[1]}";
        var result = new List<string>();
        var currentRows = new List<string>();

        for (var i = 2; i < lines.Length; i++)
        {
            var row = lines[i];
            if (currentRows.Count == 0)
            {
                currentRows.Add(row);
                continue;
            }

            var candidate = $"{header}\n{string.Join("\n", currentRows)}\n{row}";
            if (CountTokens(headingPrefix, candidate, tokenCounter) <= maxChunkTokens)
            {
                currentRows.Add(row);
            }
            else
            {
                result.Add($"{header}\n{string.Join("\n", currentRows)}");
                currentRows.Clear();
                currentRows.Add(row);
            }
        }

        if (currentRows.Count > 0)
        {
            result.Add($"{header}\n{string.Join("\n", currentRows)}");
        }

        return result;
    }

    private static int CountTokens(string headingPrefix, string rawMarkdown, ITokenCounter tokenCounter)
    {
        var cleaned = MarkdownCleaner.Clean(rawMarkdown);
        var text = string.IsNullOrWhiteSpace(headingPrefix)
            ? cleaned
            : $"{headingPrefix}\n\n{cleaned}";

        return tokenCounter.CountTokens(text);
    }
}