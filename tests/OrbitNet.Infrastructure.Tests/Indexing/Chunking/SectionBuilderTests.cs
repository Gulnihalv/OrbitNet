using Markdig;
using OrbitNet.Infrastructure.Indexing.Chunking;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class SectionBuilderTests
{
    private static List<Section> Build(string markdown)
    {
        var normalized = markdown.ReplaceLineEndings("\n");
        var ast = Markdown.Parse(normalized, MarkdownPipelineFactory.Default);
        return SectionBuilder.Build(ast, normalized);
    }

    [Fact]
    public void Build_NestedHeadings_MaintainsCorrectHeadingPathHierarchy()
    {
        const string markdown = """
            # Entity Properties

            Intro text.

            ## Column data types

            Data type info.

            ### Precision and scale

            Precision info.

            ## Maximum length

            Max length info.
            """;

        var sections = Build(markdown);

        Assert.Equal(4, sections.Count);

        Assert.Equal(["Entity Properties"], sections[0].HeadingPath);
        Assert.Equal(1, sections[0].Level);
        Assert.Equal("entity-properties", sections[0].Anchor);

        Assert.Equal(["Entity Properties", "Column data types"], sections[1].HeadingPath);
        Assert.Equal(2, sections[1].Level);
        Assert.Equal("column-data-types", sections[1].Anchor);

        Assert.Equal(["Entity Properties", "Column data types", "Precision and scale"], sections[2].HeadingPath);
        Assert.Equal(3, sections[2].Level);
        Assert.Equal("precision-and-scale", sections[2].Anchor);

        Assert.Equal(["Entity Properties", "Maximum length"], sections[3].HeadingPath);
        Assert.Equal(2, sections[3].Level);
        Assert.Equal("maximum-length", sections[3].Anchor);
    }

    [Fact]
    public void Build_TabHeadings_DoNotStartNewSections()
    {
        const string markdown = """
            ## Configuring properties

            # [Fluent API](#tab/fluent-api)

            ```csharp
            modelBuilder.Entity<Blog>().Property(b => b.Url).IsRequired();
            ```

            # [Data Annotations](#tab/data-annotations)

            ```csharp
            [Required]
            public string Url { get; set; }
            ```

            ***
            """;

        var sections = Build(markdown);

        Assert.Single(sections);
        Assert.Equal(["Configuring properties"], sections[0].HeadingPath);
        Assert.Contains("# [Fluent API](#tab/fluent-api)", sections[0].RawMarkdown);
        Assert.Contains("# [Data Annotations](#tab/data-annotations)", sections[0].RawMarkdown);
    }

    [Fact]
    public void Build_ExplicitAnchorBeforeHeading_UsesExplicitAnchor()
    {
        const string markdown = """
            # Overview

            Intro paragraph.

            <a name="custom-column-anchor"></a>

            ## Column data types

            Details here.
            """;

        var sections = Build(markdown);

        Assert.Equal(2, sections.Count);
        Assert.Equal("custom-column-anchor", sections[1].Anchor);
    }

    [Fact]
    public void Build_DuplicateHeadings_GeneratesUniqueAnchors()
    {
        const string markdown = """
            # Guide

            ## Examples

            First example.

            ## Examples

            Second example.
            """;

        var sections = Build(markdown);

        Assert.Equal(3, sections.Count);
        Assert.Equal("examples", sections[1].Anchor);
        Assert.Equal("examples-1", sections[2].Anchor);
    }

    [Fact]
    public void Build_ContentBeforeFirstHeading_CreatesLevelZeroSection()
    {
        const string markdown = """
            Preamble text before any heading.

            # Main Title

            Body text.
            """;

        var sections = Build(markdown);

        Assert.Equal(2, sections.Count);
        Assert.Empty(sections[0].HeadingPath);
        Assert.Equal(0, sections[0].Level);
        Assert.Contains("Preamble text", sections[0].RawMarkdown);
    }

    [Fact]
    public void Build_HtmlCommentBlocksWithCode_AreExcludedFromSectionBody()
    {
        const string markdown = """
            ## Many-to-many
    
            Visible intro paragraph.
    
            <!--
            ```csharp
            public class HiddenPost { }
            public class HiddenTag { }
            ```
            -->
    
            ```csharp
            public class VisiblePost { }
            ```
            """;
    
        var sections = Build(markdown);
    
        Assert.Single(sections);
        Assert.Contains("Visible intro paragraph.", sections[0].RawMarkdown);
        Assert.Contains("public class VisiblePost { }", sections[0].RawMarkdown);
        Assert.DoesNotContain("HiddenPost", sections[0].RawMarkdown);
        Assert.DoesNotContain("<!--", sections[0].RawMarkdown);
    }

    [Fact]
    public void Build_InlineAnchorInsideParagraph_DoesNotBleedIntoNextHeading()
    {
        const string markdown = """
            # Overview
    
            <a name="paragraph-anchor"></a> This anchor marks a paragraph, not the next heading.
    
            ## Next Section
    
            Section body.
            """;
    
        var sections = Build(markdown);
    
        Assert.Equal(2, sections.Count);
        Assert.Equal("next-section", sections[1].Anchor);
    }
    
    [Fact]
    public void Build_HeadingWithInlineMarkdown_StripsFormattingInHeadingPath()
    {
        const string markdown = """
            # Using `DbContext` **pooling**
    
            Body text.
            """;
    
        var sections = Build(markdown);
    
        Assert.Single(sections);
        Assert.Equal(["Using DbContext pooling"], sections[0].HeadingPath);
        Assert.Equal("using-dbcontext-pooling", sections[0].Anchor);
    }
}