using System.Security.Cryptography;
using System.Text;

namespace OrbitNet.Infrastructure.Indexing.Output;

public static class ChunkIdGenerator
{
    public static string Generate(string path, string sectionAnchor, int partIndex)
    {
        var anchor = sectionAnchor ?? string.Empty;
        var payload = $"{path}#{anchor}:{partIndex}";
        return ComputeShortSha256(payload);
    }

    public static string ComputeContentHash(string text)
    {
        return ComputeShortSha256(text ?? string.Empty);
    }

    private static string ComputeShortSha256(string payload)
    {
        var bytes = Encoding.UTF8.GetBytes(payload);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexStringLower(hash.AsSpan(0, 16));
    }
}