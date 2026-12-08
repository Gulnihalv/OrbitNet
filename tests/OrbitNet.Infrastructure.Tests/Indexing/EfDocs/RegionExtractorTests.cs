using OrbitNet.Infrastructure.Indexing.EfDocs;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.EfDocs;

public sealed class RegionExtractorTests
{
    [Fact]
    public void Extract_SimpleRegion_ReturnsRegionContent()
    {
        const string code = """
            #region Foo
            var x = 10;
            var y = 20;
            #endregion
            """;

        var result = RegionExtractor.Extract(code, "Foo");

        Assert.Equal("var x = 10;\nvar y = 20;", result);
    }

    [Fact]
    public void Extract_LeadingAndTrailingBlankLines_TrimmedProperly()
    {
        const string code = """
            #region WithBlankLines

            var x = 1;


            #endregion
            """;

        var result = RegionExtractor.Extract(code, "WithBlankLines");

        Assert.Equal("var x = 1;", result);
    }

    [Fact]
    public void Extract_OnlyBlankLinesInRegion_ReturnsNull()
    {
        const string code = """
            #region EmptyRegion


            #endregion
            """;

        Assert.Null(RegionExtractor.Extract(code, "EmptyRegion"));
    }

    [Fact]
    public void Extract_SharedLeadingIndentation_DedentsProperly()
    {
        const string code = """
                    #region Indented
                    var outer = 1;
                        var inner = 2;
                    #endregion
            """;

        var result = RegionExtractor.Extract(code, "Indented");

        const string expected = """
            var outer = 1;
                var inner = 2;
            """;

        Assert.Equal(expected.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public void Extract_NestedRegion_RemovesInnerMarkersAndDedents()
    {
        const string code = """
            public class Sample
            {
                #region Outer
                var a = 1;
                #region Inner
                if (a > 0)
                {
                    var b = 2;
                }
                #endregion
                var c = 3;
                #endregion
            }
            """;

        var result = RegionExtractor.Extract(code, "Outer");

        const string expected = """
            var a = 1;
            if (a > 0)
            {
                var b = 2;
            }
            var c = 3;
            """;

        Assert.Equal(expected.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public void Extract_MissingRegion_ReturnsNull()
    {
        const string code = """
            #region Existing
            var x = 1;
            #endregion
            """;

        Assert.Null(RegionExtractor.Extract(code, "NonExistent"));
    }

    [Fact]
    public void Extract_UnclosedRegion_ReturnsNull()
    {
        const string code = """
            #region Unclosed
            var x = 1;
            """;

        Assert.Null(RegionExtractor.Extract(code, "Unclosed"));
    }

    [Fact]
    public void Extract_PrefixName_DoesNotMatchLongerRegionName()
    {
        const string code = """
            #region FilterConfiguration
            var filtered = true;
            #endregion
            """;

        Assert.Null(RegionExtractor.Extract(code, "Filter"));
    }

    [Fact]
    public void Extract_CommentTag_ReturnsDedentedContentBetweenTags()
    {
        const string code = """
            var builder = 0;
                // <snippet_1>
                var a = 1;
                    var b = 2;
                // </snippet_1>
            var c = 3;
            """;

        var result = RegionExtractor.Extract(code, "snippet_1");

        Assert.Equal("var a = 1;\n    var b = 2;", result);
    }

    [Fact]
    public void Extract_NestedCommentTags_RemovesInnerMarkers()
    {
        const string code = """
            // <outer>
            var a = 1;
            // <inner>
            var b = 2;
            // </inner>
            // </outer>
            """;

        var result = RegionExtractor.Extract(code, "outer");

        Assert.Equal("var a = 1;\nvar b = 2;", result);
    }

    [Fact]
    public void Extract_UnclosedCommentTag_ReturnsNull()
    {
        const string code = """
            // <snippet_1>
            var a = 1;
            """;

        Assert.Null(RegionExtractor.Extract(code, "snippet_1"));
    }

    [Fact]
    public void ExtractRange_SingleLine_ReturnsExpectedLine()
    {
        var lines = Enumerable.Range(1, 25).Select(i => $"    line {i}");
        var code = string.Join("\n", lines);

        var result = RegionExtractor.ExtractRange(code, 19, 19);

        Assert.Equal("line 19", result);
    }

    [Fact]
    public void ExtractRange_LineRange_ReturnsInclusiveRangeAndDedents()
    {
        const string code = """
            line 1
                line 2
                    line 3
                line 4
            line 5
            """;

        var result = RegionExtractor.ExtractRange(code, 2, 4);

        const string expected = """
            line 2
                line 3
            line 4
            """;

        Assert.Equal(expected.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public void ExtractRange_EndLineExceedsFileLength_ClampsAndInvokesWarning()
    {
        const string code = """
            line 1
            line 2
            line 3
            """;
        string? warningMessage = null;

        var result = RegionExtractor.ExtractRange(code, 2, 10, msg => warningMessage = msg);

        Assert.Equal("line 2\nline 3", result);
        Assert.NotNull(warningMessage);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(5, 2)]
    [InlineData(-1, 3)]
    public void ExtractRange_InvalidRange_ReturnsNull(int startLine, int endLine)
    {
        const string code = """
            line 1
            line 2
            line 3
            """;

        Assert.Null(RegionExtractor.ExtractRange(code, startLine, endLine));
    }
}