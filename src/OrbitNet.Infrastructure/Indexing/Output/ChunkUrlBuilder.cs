namespace OrbitNet.Infrastructure.Indexing.Output;

public static class ChunkUrlBuilder
{
    public static string Build(string pageUrl, string? sectionAnchor, string? headingPath = null, string? documentTitle = null)
    {
        if (string.IsNullOrWhiteSpace(pageUrl))
        {
            return string.Empty;
        }

        var cleanUrl = pageUrl.Trim();

        var hashIndex = cleanUrl.IndexOf('#');
        if (hashIndex != -1)
        {
            cleanUrl = cleanUrl[..hashIndex];
        }

        cleanUrl = cleanUrl.TrimEnd('/');

        var cleanAnchor = sectionAnchor?.Trim().TrimStart('#');
        if (string.IsNullOrEmpty(cleanAnchor) || IsSingleLevelTitleHeading(headingPath, documentTitle))
        {
            return cleanUrl;
        }

        return $"{cleanUrl}#{cleanAnchor}";
    }

    private static bool IsSingleLevelTitleHeading(string? headingPath, string? documentTitle)
    {
        if (string.IsNullOrWhiteSpace(headingPath) || string.IsNullOrWhiteSpace(documentTitle))
        {
            return false;
        }

        var trimmedPath = headingPath.Trim();
        if (trimmedPath.Contains('>', StringComparison.Ordinal))
        {
            return false;
        }

        return string.Equals(trimmedPath, documentTitle.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
