using OrbitNet.Infrastructure.Indexing.Output;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Output;

public sealed class ChunkIdGeneratorTests
{
    [Fact]
    public void Generate_SameInputs_ReturnsIdenticalId()
    {
        var first = ChunkIdGenerator.Generate("core/modeling/keys.md", "primary-keys", 0);
        var second = ChunkIdGenerator.Generate("core/modeling/keys.md", "primary-keys", 0);

        Assert.Equal(first, second);
        Assert.Equal(32, first.Length);
    }

    [Fact]
    public void Generate_DifferentInputs_ReturnsDifferentIds()
    {
        var baseId = ChunkIdGenerator.Generate("core/modeling/keys.md", "primary-keys", 0);
        var diffPartIndex = ChunkIdGenerator.Generate("core/modeling/keys.md", "primary-keys", 1);
        var diffPath = ChunkIdGenerator.Generate("core/modeling/indexes.md", "primary-keys", 0);
        var diffAnchor = ChunkIdGenerator.Generate("core/modeling/keys.md", "alternate-keys", 0);

        Assert.NotEqual(baseId, diffPartIndex);
        Assert.NotEqual(baseId, diffPath);
        Assert.NotEqual(baseId, diffAnchor);
    }

    [Fact]
    public void ComputeContentHash_DependsOnlyOnText()
    {
        var first = ChunkIdGenerator.ComputeContentHash("Keys > Primary keys\n\nContent.");
        var same = ChunkIdGenerator.ComputeContentHash("Keys > Primary keys\n\nContent.");
        var changed = ChunkIdGenerator.ComputeContentHash("Keys > Primary keys\n\nChanged content.");

        Assert.Equal(first, same);
        Assert.NotEqual(first, changed);
        Assert.Equal(32, first.Length);
    }
}