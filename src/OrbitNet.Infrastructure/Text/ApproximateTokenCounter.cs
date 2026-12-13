using Microsoft.ML.Tokenizers;
using OrbitNet.Core.Text;

namespace OrbitNet.Infrastructure.Text;

public sealed class ApproximateTokenCounter : ITokenCounter
{
    private static readonly Tokenizer _tokenizer = TiktokenTokenizer.CreateForEncoding("cl100k_base");

    public int CountTokens(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return _tokenizer.CountTokens(text);
    }
}
