namespace OrbitNet.Infrastructure.Indexing.Chunking;

/// <summary>
/// İçeriğin türünü sınıflandırmaya yardımcı olan sınıf
/// </summary>
public static class ContentTypeClassifier
{
    public const string Text = "text";
    public const string Code = "code";
    public const string Mixed = "mixed";

    private const double CodeDominanceThreshold = 0.85;
    private const int ShortLabelMaxLength = 30;

    public static string Classify(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return Text;
        }

        var lines = content.ReplaceLineEndings("\n").Split('\n');
        var inCodeBlock = false;
        var hasCodeBlock = false;
        var codeChars = 0;
        var proseChars = 0;
        var proseLines = 0;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                inCodeBlock = !inCodeBlock;
                hasCodeBlock = true;
                continue;
            }

            if (trimmed.Length == 0)
            {
                continue;
            }

            if (inCodeBlock)
            {
                codeChars += trimmed.Length;
            }
            else
            {
                proseChars += trimmed.Length;
                proseLines++;
            }
        }

        if (!hasCodeBlock || codeChars == 0)
        {
            return Text;
        }

        if (proseChars == 0)
        {
            return Code;
        }

        var codeRatio = (double)codeChars / (codeChars + proseChars);
        if (codeRatio >= CodeDominanceThreshold || (proseLines == 1 && proseChars <= ShortLabelMaxLength))
        {
            return Code;
        }

        return Mixed;
    }
}