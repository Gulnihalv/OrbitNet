using System.Text.Json;

namespace OrbitNet.Infrastructure.Indexing.Output;

/// <summary><see cref="JsonlChunkWriter"/>'ın yazdığı dosyayı geri okur.</summary>
public static class JsonlChunkReader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static async Task<IReadOnlyList<ChunkRecord>> ReadAsync(string filePath, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var records = new List<ChunkRecord>();
        var lineNumber = 0;
        await foreach (var line in File.ReadLinesAsync(filePath, ct))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                records.Add(JsonSerializer.Deserialize<ChunkRecord>(line, SerializerOptions)
                    ?? throw new JsonException("Boş satır."));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"{filePath}:{lineNumber} geçerli bir parça kaydı değil.", ex);
            }
        }

        return records;
    }
}
