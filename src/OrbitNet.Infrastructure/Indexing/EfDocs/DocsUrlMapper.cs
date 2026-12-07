namespace OrbitNet.Infrastructure.Indexing.EfDocs;

public static class DocsUrlMapper
{
    public static string Map(string relativePath, string baseUrl = "https://learn.microsoft.com/en-us/ef")
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(relativePath));
        }

        // Relative path'i normalize ediyoruz
        var normalizedPath = relativePath.Trim().Replace('\\', '/').Trim('/');

        // .md uzantısını kaldırıyoruz
        if (normalizedPath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            normalizedPath = normalizedPath[..^3];
        }

        // index.md kuralları
        // Eğer path "index.md" ile bitiyorsa, onu kaldırıyoruz
        if (normalizedPath.EndsWith("/index", StringComparison.OrdinalIgnoreCase))
        {
            normalizedPath = normalizedPath[..^6];
        }
        // eğer path "index.md" ise, onu kaldırıyoruz
        else if (normalizedPath.Equals("index", StringComparison.OrdinalIgnoreCase))
        {
            normalizedPath = string.Empty;
        }

        // baseUrl ile normalizedPath birleştirme
        var trimmedBase = baseUrl.TrimEnd('/');
        return string.IsNullOrEmpty(normalizedPath) ? trimmedBase : $"{trimmedBase}/{normalizedPath}";
    }
}
