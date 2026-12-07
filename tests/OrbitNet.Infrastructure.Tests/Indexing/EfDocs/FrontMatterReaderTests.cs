using OrbitNet.Infrastructure.Indexing.EfDocs;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.EfDocs;

public sealed class FrontMatterReaderTests
{
    [Fact]
    public void Read_StandardFrontMatter_ExtractsFieldsAndBody()
    {
        const string markdown = """
            ---
            title: Entity Properties - EF Core
            uid: core/modeling/entity-properties
            description: Configuring entity properties in Entity Framework Core
            ms.date: 01/15/2026
            ---

            # Entity Properties

            Body content here.
            """;

        var result = FrontMatterReader.Read(markdown);

        Assert.Equal("Entity Properties", result.Title);
        Assert.Equal("core/modeling/entity-properties", result.Uid);
        Assert.Equal("Configuring entity properties in Entity Framework Core", result.Description);
        Assert.Equal("# Entity Properties\n\nBody content here.", result.Body);
    }

    [Fact]
    public void Read_QuotedTitleWithColonAndEfCoreSuffix_CleansProperly()
    {
        const string markdown = """
            ---
            title: "EF Core: What's New - EF Core"
            uid: 'core/what-is-new/ef-core-10.0/whatsnew'
            ---
            Content
            """;

        var result = FrontMatterReader.Read(markdown);

        Assert.Equal("EF Core: What's New", result.Title);
        Assert.Equal("core/what-is-new/ef-core-10.0/whatsnew", result.Uid);
        Assert.Null(result.Description);
        Assert.Equal("Content", result.Body);
    }

    [Fact]
    public void Read_WithUtf8BomAndCrlf_ParsesNormally()
    {
        const string markdown = "\uFEFF---\r\ntitle: Overview - EF Core\r\n---\r\n\r\nHello";

        var result = FrontMatterReader.Read(markdown);

        Assert.Equal("Overview", result.Title);
        Assert.Equal("Hello", result.Body);
    }

    [Fact]
    public void Read_WithoutFrontMatter_ReturnsNullFieldsAndFullBody()
    {
        const string markdown = """
            # Just a Heading

            Some paragraph.
            """;

        var result = FrontMatterReader.Read(markdown);

        Assert.Null(result.Title);
        Assert.Null(result.Uid);
        Assert.Null(result.Description);
        Assert.Equal("# Just a Heading\n\nSome paragraph.", result.Body);
    }

    [Fact]
    public void Read_UnclosedFrontMatter_ReturnsNullFieldsAndFullBody()
    {
        const string markdown = """
            ---
            title: Broken File
            # Missing closing delimiter
            """;

        var result = FrontMatterReader.Read(markdown);

        Assert.Null(result.Title);
        Assert.Equal(markdown.ReplaceLineEndings("\n"), result.Body);
    }

    [Fact]
    public void Read_FrontMatterOnlyWithoutBody_ReturnsEmptyBody()
    {
        const string markdown = "---\ntitle: Only Meta - EF Core\n---";

        var result = FrontMatterReader.Read(markdown);

        Assert.Equal("Only Meta", result.Title);
        Assert.Equal(string.Empty, result.Body);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Read_EmptyOrWhitespace_ThrowsArgumentException(string markdown)
    {
        Assert.Throws<ArgumentException>(() => FrontMatterReader.Read(markdown));
    }
}