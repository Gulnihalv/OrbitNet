using System.Reflection;
using System.Text.Json;
using OrbitNet.Core.Rag;

namespace OrbitNet.Infrastructure.Fakes;

/// <summary>Gömülü JSON'daki sahte EF Core parçalarını yükler.</summary>
internal static class FakeChunkStore
{
    private const string ResourceName = "OrbitNet.Infrastructure.Fakes.fake-chunks.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static IReadOnlyList<RetrievedChunk> Chunks { get; } = Load();

    private static List<RetrievedChunk> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Gömülü kaynak bulunamadı: {ResourceName}");
        return JsonSerializer.Deserialize<List<RetrievedChunk>>(stream, JsonOptions)
            ?? throw new InvalidOperationException("fake-chunks.json okunamadı.");
    }
}
