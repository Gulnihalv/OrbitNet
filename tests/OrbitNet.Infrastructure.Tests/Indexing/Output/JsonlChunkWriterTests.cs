using System.Text.Json;
using OrbitNet.Infrastructure.Indexing.Output;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Output;

public sealed class JsonlChunkWriterTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"orbitnet-jsonl-{Guid.NewGuid():N}");

    [Fact]
    public async Task WriteAsync_WritesValidSnakeCaseJsonlAndPreservesTurkishCharacters()
    {
        var filePath = Path.Combine(_tempDir, "nested", "chunks.jsonl");
        var records = new[]
        {
            new ChunkRecord
            {
                Id = "id-1",
                ContentHash = "hash-1",
                Repo = "dotnet/EntityFramework.Docs",
                Path = "core/modeling/keys.md",
                Url = "https://learn.microsoft.com/en-us/ef/core/modeling/keys#primary-keys",
                Title = "Keys",
                HeadingPath = "Keys > Primary keys",
                SectionAnchor = "primary-keys",
                Ordinal = 0,
                ContentType = "mixed",
                Product = "ef-core",
                Version = "10.0",
                CommitSha = "abc123",
                Content = "Türkçe karakter testi: ğüşıöç ĞÜŞİÖÇ ve `List<int>`",
                TokenCount = 15,
                CharCount = 52
            },
            new ChunkRecord
            {
                Id = "id-2",
                ContentHash = "hash-1",
                Repo = "dotnet/EntityFramework.Docs",
                Path = "core/modeling/keys.md",
                Url = "https://learn.microsoft.com/en-us/ef/core/modeling/keys#alternate-keys",
                Title = "Keys",
                HeadingPath = "Keys > Alternate keys",
                SectionAnchor = "alternate-keys",
                Ordinal = 1,
                ContentType = "text",
                Product = "ef-core",
                Version = "10.0",
                CommitSha = "abc123",
                Content = "Alternate key content.",
                TokenCount = 4,
                CharCount = 22
            }
        };

        await JsonlChunkWriter.WriteAsync(filePath, records);

        var lines = await File.ReadAllLinesAsync(filePath);
        Assert.Equal(2, lines.Length);

        // snake_case ve Türkçe karakter kontrolü
        Assert.Contains("\"heading_path\":\"Keys > Primary keys\"", lines[0]);
        Assert.Contains("\"token_count\":15", lines[0]);
        Assert.Contains("ğüşıöç ĞÜŞİÖÇ", lines[0]);
        Assert.Contains("List<int>", lines[0]);

        // Geri okuma (round-trip) kontrolü
        var readOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        var deserialized = lines.Select(line => JsonSerializer.Deserialize<ChunkRecord>(line, readOptions)!).ToList();

        Assert.Equal(2, deserialized.Count);
        Assert.Equal("id-1", deserialized[0].Id);
        Assert.Equal(records[0].Content, deserialized[0].Content);
        Assert.Equal("id-2", deserialized[1].Id);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}