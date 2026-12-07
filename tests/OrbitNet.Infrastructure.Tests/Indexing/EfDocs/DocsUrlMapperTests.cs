using OrbitNet.Infrastructure.Indexing.EfDocs;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.EfDocs;

public sealed class DocsUrlMapperTests
{
    [Theory]
    [InlineData("core/modeling/entity-properties.md", "https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties")]
    [InlineData("core/testing/index.md", "https://learn.microsoft.com/en-us/ef/core/testing")]
    [InlineData("index.md", "https://learn.microsoft.com/en-us/ef")]
    [InlineData(@"core\what-is-new\ef-core-10.0\whatsnew.md", "https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew")]
    [InlineData("/core/modeling/indexes.md", "https://learn.microsoft.com/en-us/ef/core/modeling/indexes")]
    [InlineData("CORE/TESTING/INDEX.MD", "https://learn.microsoft.com/en-us/ef/CORE/TESTING")]
    public void Map_ValidRelativePath_ReturnsExpectedUrl(string relativePath, string expectedUrl)
    {
        var result = DocsUrlMapper.Map(relativePath);

        Assert.Equal(expectedUrl, result);
    }

    [Theory]
    [InlineData("https://learn.microsoft.com/en-us/ef/", "core/modeling/keys.md", "https://learn.microsoft.com/en-us/ef/core/modeling/keys")]
    [InlineData("https://learn.microsoft.com/en-us/ef/", "index.md", "https://learn.microsoft.com/en-us/ef")]
    public void Map_BaseUrlWithTrailingSlash_DoesNotProduceDoubleSlash(string baseUrl, string relativePath, string expectedUrl)
    {
        var result = DocsUrlMapper.Map(relativePath, baseUrl);

        Assert.Equal(expectedUrl, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Map_EmptyOrWhitespacePath_ThrowsArgumentException(string relativePath)
    {
        Assert.Throws<ArgumentException>(() => DocsUrlMapper.Map(relativePath));
    }
}