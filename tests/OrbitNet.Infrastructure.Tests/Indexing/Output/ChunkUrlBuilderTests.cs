using OrbitNet.Infrastructure.Indexing.Output;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Output;

public sealed class ChunkUrlBuilderTests
{
    [Fact]
    public void Build_WithAnchor_AppendsHashAnchor()
    {
        var url = ChunkUrlBuilder.Build(
            "https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties",
            "column-data-types",
            "Entity Properties > Column data types",
            "Entity Properties");

        Assert.Equal(
            "https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties#column-data-types",
            url);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_WithoutAnchor_ReturnsCleanPageUrl(string? anchor)
    {
        var url = ChunkUrlBuilder.Build(
            "https://learn.microsoft.com/en-us/ef/core/modeling/",
            anchor);

        Assert.Equal("https://learn.microsoft.com/en-us/ef/core/modeling", url);
    }

    [Fact]
    public void Build_SingleLevelH1MatchingDocumentTitle_OmitsAnchor()
    {
        var url = ChunkUrlBuilder.Build(
            "https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties",
            "entity-properties",
            "Entity Properties",
            "Entity Properties");

        Assert.Equal("https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties", url);
    }

    [Fact]
    public void Build_PageUrlWithExistingHashAndLeadingHashAnchor_NormalizesProperly()
    {
        var url = ChunkUrlBuilder.Build(
            "https://learn.microsoft.com/en-us/ef/core/modeling/#old-anchor",
            "#new-anchor");

        Assert.Equal("https://learn.microsoft.com/en-us/ef/core/modeling#new-anchor", url);
    }
}