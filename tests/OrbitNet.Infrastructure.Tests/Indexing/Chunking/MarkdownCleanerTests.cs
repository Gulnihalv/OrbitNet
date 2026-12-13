using OrbitNet.Infrastructure.Indexing.Chunking;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class MarkdownCleanerTests
{
    [Fact]
    public void Clean_RemovesAnchorTags()
    {
        const string input = """
            <a name="column-types"></a>
            <a id='alt-anchor' />

            ## Column data types
            """;

        var result = MarkdownCleaner.Clean(input);

        Assert.Equal("## Column data types", result);
    }

    [Fact]
    public void Clean_ConvertsTabHeadingsAndRemovesTabSeparator()
    {
        const string input = """
            # [Fluent API](#tab/fluent-api)

            Configure with Fluent API.

            # [Data Annotations](#tab/data-annotations)

            Configure with attributes.

            ***
            """;

        var result = MarkdownCleaner.Clean(input);

        const string expected = """
            Fluent API:

            Configure with Fluent API.

            Data Annotations:

            Configure with attributes.
            """;

        Assert.Equal(expected.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public void Clean_SimplifiesXrefLinksAndTags()
    {
        const string input = """
            Use [EntityTypeBuilder](xref:Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder)
            with <xref:Microsoft.EntityFrameworkCore.DbContext?displayProperty=nameWithType>.
            """;

        var result = MarkdownCleaner.Clean(input);

        Assert.Equal("Use EntityTypeBuilder\nwith DbContext.", result);
    }

    [Fact]
    public void Clean_DoesNotModifyContentInsideCodeBlocks()
    {
        const string input = """
            Text with [DbContext](xref:Microsoft.EntityFrameworkCore.DbContext).

            ```html
            <a name="keep-me"></a>
            # [Not a Tab](#tab/example)
            <xref:Keep.This.Intact>
            ***
            ```
            """;

        var result = MarkdownCleaner.Clean(input);

        Assert.Contains("Text with DbContext.", result);
        Assert.Contains("<a name=\"keep-me\"></a>", result);
        Assert.Contains("# [Not a Tab](#tab/example)", result);
        Assert.Contains("<xref:Keep.This.Intact>", result);
        Assert.Contains("***", result);
    }

    [Fact]
    public void Clean_CollapsesExcessiveNewlines()
    {
        const string input = "Paragraph 1\n\n\n\n\nParagraph 2";

        var result = MarkdownCleaner.Clean(input);

        Assert.Equal("Paragraph 1\n\nParagraph 2", result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n\t  ")]
    public void Clean_EmptyOrWhitespace_ReturnsEmptyString(string input)
    {
        var result = MarkdownCleaner.Clean(input);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void Clean_RemovesNobrTagsAndDashThematicBreaks_PreservesTableSeparators()
    {
        const string input = """
            | Option | Description |
            |:-------|:------------|
            | <nobr>`-o`</nobr> | Output directory |
    
            ---
            """;
    
        var result = MarkdownCleaner.Clean(input);
    
        Assert.DoesNotContain("<nobr>", result);
        Assert.DoesNotContain("</nobr>", result);
        Assert.Contains("| `-o` | Output directory |", result);
        Assert.Contains("|:-------|:------------|", result);
        Assert.False(result.EndsWith("---", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Use ValueComparer`1 here.", "Use ValueComparer<T> here.")]
    [InlineData("Use Dictionary`2 here.", "Use Dictionary<T1, T2> here.")]
    [InlineData("Use ValueComparer%601 here.", "Use ValueComparer<T> here.")]
    public void Clean_ConvertsGenericArityToTypeParameters(string input, string expected)
    {
        var result = MarkdownCleaner.Clean(input);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("<xref:Microsoft.EntityFrameworkCore.DbContext.SaveChangesAsync*>", "SaveChangesAsync")]
    [InlineData("<xref:Microsoft.EntityFrameworkCore.DbContext.OnModelCreating%2A>", "OnModelCreating")]
    [InlineData("<xref:Microsoft.EntityFrameworkCore.DbContext.Add*?displayProperty=nameWithType>", "Add")]
    public void Clean_RemovesOverloadMarkerFromCrossReferenceTags(string input, string expected)
    {
        Assert.Equal(expected, MarkdownCleaner.Clean(input));
    }

    [Fact]
    public void Clean_KeepsEmphasisAsterisks()
    {
        const string input = "Discriminators are *complete* and **required**";

        Assert.Equal(input, MarkdownCleaner.Clean(input));
    }
}