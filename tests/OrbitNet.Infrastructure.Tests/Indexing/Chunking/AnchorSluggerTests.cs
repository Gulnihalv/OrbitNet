using OrbitNet.Infrastructure.Indexing.Chunking;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class AnchorSluggerTests
{
    [Theory]
    [InlineData("Column data types", "column-data-types")]
    [InlineData("What's New in EF Core 10?", "whats-new-in-ef-core-10")]
    [InlineData("EF Core: Getting Started!", "ef-core-getting-started")]
    [InlineData("Using `DbContext` in ASP.NET Core", "using-dbcontext-in-aspnet-core")]
    [InlineData("  Multiple   Spaces -- and   Hyphens  ", "multiple-spaces-and-hyphens")]
    [InlineData("See [Entity Properties](https://learn.microsoft.com/ef) here", "see-entity-properties-here")]
    public void Slugify_ValidHeading_ReturnsExpectedSlug(string heading, string expected)
    {
        var result = AnchorSlugger.Slugify(heading);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("??? !!! ---")]
    public void Slugify_EmptyOrPunctuationOnly_ReturnsEmptyString(string heading)
    {
        var result = AnchorSlugger.Slugify(heading);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void NextAnchor_DuplicateHeadings_AppendsIncrementalSuffix()
    {
        var slugger = new AnchorSlugger();

        Assert.Equal("example", slugger.NextAnchor("Example"));
        Assert.Equal("example-1", slugger.NextAnchor("Example"));
        Assert.Equal("example-2", slugger.NextAnchor("example"));
    }

    [Fact]
    public void NextAnchor_DifferentHeadingsWithSameSlug_TreatsAsDuplicate()
    {
        var slugger = new AnchorSlugger();

        Assert.Equal("whats-new", slugger.NextAnchor("What's New"));
        Assert.Equal("whats-new-1", slugger.NextAnchor("Whats New?"));
    }

    [Fact]
    public void NextAnchor_EmptyOrPunctuationOnlyHeading_FallsBackToSection()
    {
        var slugger = new AnchorSlugger();

        Assert.Equal("section", slugger.NextAnchor("???"));
        Assert.Equal("section-1", slugger.NextAnchor("   "));
    }

    [Fact]
    public void NextAnchor_SeparateInstances_DoNotShareState()
    {
        var first = new AnchorSlugger();
        var second = new AnchorSlugger();

        Assert.Equal("overview", first.NextAnchor("Overview"));
        Assert.Equal("overview", second.NextAnchor("Overview"));
    }
}