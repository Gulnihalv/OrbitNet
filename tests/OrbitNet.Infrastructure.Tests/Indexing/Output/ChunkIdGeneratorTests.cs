using OrbitNet.Infrastructure.Indexing.Output;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Output;

public sealed class ChunkIdGeneratorTests
{
    [Fact]
    public void Generate_SameInputs_ReturnsIdenticalId()
    {
        var first = ChunkIdGenerator.Generate("core/modeling/keys.md", 0, "abc1234");
        var second = ChunkIdGenerator.Generate("core/modeling/keys.md", 0, "abc1234");

        Assert.Equal(first, second);
        Assert.Equal(32, first.Length);
    }

    [Fact]
    public void Generate_DifferentInputs_ReturnsDifferentIds()
    {
        var baseId = ChunkIdGenerator.Generate("core/modeling/keys.md", 0, "abc1234");
        var diffOrdinal = ChunkIdGenerator.Generate("core/modeling/keys.md", 1, "abc1234");
        var diffPath = ChunkIdGenerator.Generate("core/modeling/indexes.md", 0, "abc1234");
        var diffCommit = ChunkIdGenerator.Generate("core/modeling/keys.md", 0, "def5678");

        Assert.NotEqual(baseId, diffOrdinal);
        Assert.NotEqual(baseId, diffPath);
        Assert.NotEqual(baseId, diffCommit);
    }
}