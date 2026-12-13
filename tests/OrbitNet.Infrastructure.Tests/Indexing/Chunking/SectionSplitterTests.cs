using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Text;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class SectionSplitterTests
{
    private readonly ApproximateTokenCounter _tokenCounter = new();

    [Fact]
    public void Split_MaxChunkTokensIsNull_ReturnsSectionsUnchanged()
    {
        var sections = new List<Section>
        {
            new(["Guide", "Overview"], "overview", 2, "Some content.")
        };

        var result = SectionSplitter.Split(sections, maxChunkTokens: null, _tokenCounter);

        Assert.Single(result);
        Assert.Equal("Some content.", result[0].RawMarkdown);
    }

    [Fact]
    public void Split_OversizedProseSection_SplitsOnParagraphBoundariesAndPreservesMetadata()
    {
        var paragraph1 = string.Join(' ', Enumerable.Repeat("Entity Framework Core maps domain classes to relational tables.", 10));
        var paragraph2 = string.Join(' ', Enumerable.Repeat("Migrations keep the database schema aligned with the model.", 10));
        var paragraph3 = string.Join(' ', Enumerable.Repeat("Change tracking detects modifications automatically before SaveChanges.", 10));

        var section = new Section(
            ["Modeling", "Overview"],
            "overview",
            2,
            $"{paragraph1}\n\n{paragraph2}\n\n{paragraph3}");

        var result = SectionSplitter.Split([section], maxChunkTokens: 150, _tokenCounter);

        Assert.True(result.Count >= 2);
        Assert.All(result, s =>
        {
            Assert.Equal(["Modeling", "Overview"], s.HeadingPath);
            Assert.Equal("overview", s.Anchor);
            Assert.Equal(2, s.Level);
        });
    }

    [Fact]
    public void Split_OversizedCodeBlock_IsNeverSplitInHalf()
    {
        var codeLines = Enumerable.Range(1, 40)
            .Select(i => $"    public string Property{i} {{ get; set; }} = string.Empty;");
        var largeCodeBlock = $"```csharp\npublic class LargeEntity\n{{\n{string.Join("\n", codeLines)}\n}}\n```";

        var section = new Section(
            ["Modeling", "Large Entity"],
            "large-entity",
            2,
            $"Intro paragraph before code.\n\n{largeCodeBlock}\n\nClosing paragraph after code.");

        var result = SectionSplitter.Split([section], maxChunkTokens: 100, _tokenCounter);

        Assert.True(result.Count >= 2);
        var codeChunk = Assert.Single(result, s => s.RawMarkdown.Contains("public class LargeEntity", StringComparison.Ordinal));
        Assert.Contains("Property1", codeChunk.RawMarkdown);
        Assert.Contains("Property40", codeChunk.RawMarkdown);
    }

    [Fact]
    public void Split_OversizedTable_RepeatsHeaderInEachSubTable()
    {
        var rows = Enumerable.Range(1, 20)
            .Select(i => $"| Provider{i} | NuGet.Package.Provider{i} | Supports EF Core 10 and relational queries |");
        var table = $"| Provider | Package | Notes |\n| --- | --- | --- |\n{string.Join("\n", rows)}";

        var section = new Section(
            ["Database Providers", "Current providers"],
            "current-providers",
            2,
            table);

        var result = SectionSplitter.Split([section], maxChunkTokens: 120, _tokenCounter);

        Assert.True(result.Count >= 2);
        Assert.All(result, s =>
        {
            Assert.StartsWith("| Provider | Package | Notes |\n| --- | --- | --- |", s.RawMarkdown, StringComparison.Ordinal);
            Assert.Equal("current-providers", s.Anchor);
        });
    }

    [Fact]
    public void Split_ShortDescriptionFollowedByLargeCodeBlock_KeepsThemTogether()
    {
        var intro = string.Join(' ', Enumerable.Repeat("Entity Framework Core maps domain classes to relational tables.", 3));
        const string description = "Configure the entity as follows:";
        var codeLines = Enumerable.Range(1, 40)
            .Select(i => $"    public string Property{i} {{ get; set; }} = string.Empty;");
        var largeCodeBlock = $"```csharp\npublic class LargeEntity\n{{\n{string.Join("\n", codeLines)}\n}}\n```";

        var section = new Section(
            ["Modeling", "Large Entity"],
            "large-entity",
            2,
            $"{intro}\n\n{description}\n\n{largeCodeBlock}");

        var result = SectionSplitter.Split([section], maxChunkTokens: 100, _tokenCounter);

        Assert.Equal(2, result.Count);
        Assert.Equal(intro, result[0].RawMarkdown);
        Assert.Equal($"{description}\n\n{largeCodeBlock}", result[1].RawMarkdown);
    }
}