using OrbitNet.Infrastructure.Indexing.Chunking;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Chunking;

public sealed class SectionMergerTests
{
    [Fact]
    public void Merge_ShortIntroFollowedByChildSection_PrependsIntroToChild()
    {
        var sections = new List<Section>
        {
            new(["Modeling"], "modeling", 1, "Short intro."),
            new(["Modeling", "Keys"], "keys", 2, "Keys body content.")
        };

        var merged = SectionMerger.Merge(sections, shortIntroThreshold: 200);

        Assert.Single(merged);
        Assert.Equal(["Modeling", "Keys"], merged[0].HeadingPath);
        Assert.Equal("keys", merged[0].Anchor);
        Assert.Equal("Short intro.\n\nKeys body content.", merged[0].RawMarkdown);
    }

    [Fact]
    public void Merge_LongIntroFollowedByChildSection_KeepsIntroStandalone()
    {
        var longIntro = new string('a', 250);
        var sections = new List<Section>
        {
            new(["Modeling"], "modeling", 1, longIntro),
            new(["Modeling", "Keys"], "keys", 2, "Keys body content.")
        };

        var merged = SectionMerger.Merge(sections, shortIntroThreshold: 200);

        Assert.Equal(2, merged.Count);
        Assert.Equal(["Modeling"], merged[0].HeadingPath);
        Assert.Equal(longIntro, merged[0].RawMarkdown);
        Assert.Equal(["Modeling", "Keys"], merged[1].HeadingPath);
    }

    [Fact]
    public void Merge_ShortLeafSectionWithoutChild_IsNotLost()
    {
        var sections = new List<Section>
        {
            new(["Modeling", "Keys"], "keys", 2, "Short leaf 1."),
            new(["Modeling", "Indexes"], "indexes", 2, "Short leaf 2.")
        };

        var merged = SectionMerger.Merge(sections, shortIntroThreshold: 200);

        Assert.Equal(2, merged.Count);
        Assert.Equal("Short leaf 1.", merged[0].RawMarkdown);
        Assert.Equal("Short leaf 2.", merged[1].RawMarkdown);
    }

    [Fact]
    public void Merge_ChainedShortIntros_MergesIntoFirstDeepChild()
    {
        var sections = new List<Section>
        {
            new(["H1"], "h1", 1, "H1 intro."),
            new(["H1", "H2"], "h2", 2, "H2 intro."),
            new(["H1", "H2", "H3"], "h3", 3, "H3 body.")
        };

        var merged = SectionMerger.Merge(sections, shortIntroThreshold: 200);

        Assert.Single(merged);
        Assert.Equal(["H1", "H2", "H3"], merged[0].HeadingPath);
        Assert.Equal("H1 intro.\n\nH2 intro.\n\nH3 body.", merged[0].RawMarkdown);
    }
}