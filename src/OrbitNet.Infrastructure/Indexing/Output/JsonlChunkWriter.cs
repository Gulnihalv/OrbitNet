using System.Text;
using System.Text.Json;

namespace OrbitNet.Infrastructure.Indexing.Output;

/// <summary>
/// Writes a collection of <see cref="ChunkRecord"/> objects to a JSONL file.
/// </summary>
public static class JsonlChunkWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    public static async Task WriteAsync(string filePath, IEnumerable<ChunkRecord> records, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(records);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var writer = new StreamWriter(filePath, append: false, Utf8WithoutBom);
        foreach (var record in records)
        {
            ct.ThrowIfCancellationRequested();
            var json = JsonSerializer.Serialize(record, SerializerOptions);
            await writer.WriteLineAsync(json.AsMemory(), ct);
        }

        await writer.FlushAsync(ct);
    }
}