namespace OrbitNet.Infrastructure.Indexing.EfDocs;

public sealed record FrontMatterResult(
    string? Title,
    string? Uid,
    string? Description,
    string Body);

public static class FrontMatterReader
{
    // .md dosyalarının başında bulunan front matter kısmını okuyup, title, uid ve description değerlerini döndüren bir metot
    public static FrontMatterResult Read(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(markdown));
        }
        
        var normalized = markdown.TrimStart('\uFEFF').ReplaceLineEndings("\n");
        if (!normalized.StartsWith("---\n", StringComparison.OrdinalIgnoreCase))
        {
            return new FrontMatterResult(null, null, null, normalized);
        }

        // key value çiftleri ayrılıyor
        var frontMatterEndIndex = normalized.IndexOf("\n---", 3, StringComparison.Ordinal);
        if (frontMatterEndIndex == -1)
        {
            return new FrontMatterResult(null, null, null, normalized);
        }

        // "\n---" sonrasındaki karakter: ya dosya sonu ya da '\n' olmalı
        var afterDelimiterIndex = frontMatterEndIndex + 4;
        if (afterDelimiterIndex < normalized.Length && normalized[afterDelimiterIndex] != '\n')
        {
            return new FrontMatterResult(null, null, null, normalized);
        }

        var frontMatterContent = normalized[4..frontMatterEndIndex];

        // front matter ":" her satırdakileri bulma
        var frontMatterLines = frontMatterContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var frontMatterDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in frontMatterLines)
        {
            var separatorIndex = line.IndexOf(':');
            if (separatorIndex > 0)
            {
                var key = line[..separatorIndex].Trim();
                var value = line[(separatorIndex + 1)..].Trim().Trim('"', '\'');
                frontMatterDict[key] = value;
            }
        }
        
        // title, uid ve description değerlerini alıyoruz
        frontMatterDict.TryGetValue("title", out var title);
        frontMatterDict.TryGetValue("uid", out var uid);
        frontMatterDict.TryGetValue("description", out var description);

        if (title is not null && title.EndsWith(" - EF Core", StringComparison.OrdinalIgnoreCase))
        {
            title = title[..^" - EF Core".Length].TrimEnd();
        }

        // front matter kısmını markdown'dan çıkarıyoruz
        var body = afterDelimiterIndex < normalized.Length ? normalized[afterDelimiterIndex..].TrimStart('\n') : string.Empty;
        return new FrontMatterResult(title, uid, description, body);
    }
}
