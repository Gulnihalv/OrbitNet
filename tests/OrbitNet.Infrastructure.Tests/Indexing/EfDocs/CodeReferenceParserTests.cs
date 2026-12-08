using OrbitNet.Infrastructure.Indexing.EfDocs;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.EfDocs;

public sealed class CodeReferenceParserTests
{
    [Theory]
    [InlineData("[!code-csharp[Main](../../../NamedFilters.cs#FilterConfiguration)]", "csharp", "../../../NamedFilters.cs", "FilterConfiguration", null, null)]
    [InlineData("[!code-csharp[Main](../../../IgnoreProperty.cs?name=IgnoreProperty&highlight=6)]", "csharp", "../../../IgnoreProperty.cs", "IgnoreProperty", null, null)]
    [InlineData("[!code-csharp[Main](../../../ColumnName.cs?Name=ColumnName&highlight=3)]", "csharp", "../../../ColumnName.cs", "ColumnName", null, null)]
    [InlineData("[!code-csharp[](../../../Sample.cs?range=10-17)]", "csharp", "../../../Sample.cs", null, 10, 17)]
    [InlineData("[!code-csharp[](../../../Sample.cs?range=19)]", "csharp", "../../../Sample.cs", null, 19, 19)]
    [InlineData("[!code-csharp[](../../../Dosya.cs)]", "csharp", "../../../Dosya.cs", null, null, null)]
    [InlineData(":::code language=\"json\" source=\"../../../appsettings.json\":::", "json", "../../../appsettings.json", null, null, null)]
    [InlineData(":::code language=\"csharp\" source=\"../../../../samples/end2end/PlanetaryDocs/PlanetaryDocs.DataAccess/DocsContext.cs\" range=\"31-33\":::", "csharp", "../../../../samples/end2end/PlanetaryDocs/PlanetaryDocs.DataAccess/DocsContext.cs", null, 31, 33)]
    public void Parse_ValidReferences_ReturnsExpectedResult(
        string line,
        string expectedLang,
        string expectedPath,
        string? expectedRegion,
        int? expectedStart,
        int? expectedEnd)
    {
        var result = CodeReferenceParser.Parse(line);

        Assert.NotNull(result);
        Assert.Equal(expectedLang, result.Language);
        Assert.Equal(expectedPath, result.Path);
        Assert.Equal(expectedRegion, result.RegionName);
        Assert.Equal(expectedStart, result.StartLine);
        Assert.Equal(expectedEnd, result.EndLine);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("## Normal Heading")]
    [InlineData("Some text with [a link](https://example.com)")]
    [InlineData(":::code language=\"csharp\" unknown=\"1\":::")]
    public void Parse_NonOrMalformedCodeReference_ReturnsNull(string line)
    {
        Assert.Null(CodeReferenceParser.Parse(line));
    }

    [Theory]
    [InlineData("[!code-csharp[Main](../../../Foo.cs)]", true)]
    [InlineData(":::code language=\"csharp\" source=\"../../../Foo.cs\":::", true)]
    [InlineData(":::code language=\"csharp\" unknown=\"1\":::", true)]
    [InlineData("## Normal Heading", false)]
    [InlineData("Some text", false)]
    public void LooksLikeCodeReference_ReturnsExpected(string line, bool expected)
    {
        Assert.Equal(expected, CodeReferenceParser.LooksLikeCodeReference(line));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("5-")]
    [InlineData("-5")]
    [InlineData("1-3,7-9")]
    public void Parse_ReturnsNullWhenRangeCannotBeRead(string range)
    {
        Assert.Null(CodeReferenceParser.Parse($"[!code-csharp[Main](Sample.cs?range={range})]"));
    }
}
