using System.Text.RegularExpressions;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public sealed partial class AnchorSlugger
{
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]+\)")]
    private static partial Regex MarkdownLinkRegex();
    
    [GeneratedRegex(@"[^\p{L}\p{N}\s-]")]
    private static partial Regex PunctuationRegex();
    
    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex WhitespaceOrHyphenRegex();
    
    public static string Slugify(string heading)
    {
        if (string.IsNullOrWhiteSpace(heading))
        {
            return string.Empty;
        }
    
        var cleaned = MarkdownLinkRegex().Replace(heading, "$1").ToLowerInvariant();
        cleaned = PunctuationRegex().Replace(cleaned, string.Empty);
        cleaned = WhitespaceOrHyphenRegex().Replace(cleaned, "-");
    
        return cleaned.Trim('-');
    }
    
    public string NextAnchor(string heading)
    {
        var slug = Slugify(heading);
        if (string.IsNullOrEmpty(slug))
        {
            slug = "section";
        }
    
        if (_counts.TryGetValue(slug, out var count))
        {
            _counts[slug] = count + 1;
            return $"{slug}-{count + 1}";
        }
    
        _counts[slug] = 0;
        return slug;
    }
}
