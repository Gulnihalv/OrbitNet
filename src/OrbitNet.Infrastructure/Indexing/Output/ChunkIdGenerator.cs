using System.Security.Cryptography;
using System.Text;

namespace OrbitNet.Infrastructure.Indexing.Output;

public static class ChunkIdGenerator
{
    public static string Generate(string path, int ordinal, string commitSha)
    {
        var payload = $"{commitSha}:{path}:{ordinal}";
        var bytes = Encoding.UTF8.GetBytes(payload);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexStringLower(hash.AsSpan(0, 16));
    }
}