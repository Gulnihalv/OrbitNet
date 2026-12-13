using Markdig;
using OrbitNet.Core.Indexing;
using OrbitNet.Core.Text;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public sealed class DocfxMarkdownChunker : IChunker
{
    private readonly MarkdownPipeline _pipeline;
    private readonly ChunkingOptions _options;
    private readonly ITokenCounter _tokenCounter;

    public DocfxMarkdownChunker(ChunkingOptions options, ITokenCounter tokenCounter, MarkdownPipeline? pipeline = null)
    {
        _options = options;
        _tokenCounter = tokenCounter;
        _pipeline = pipeline ?? MarkdownPipelineFactory.Default;
    }

    public IEnumerable<ChunkDraft> Chunk(SourceDocument document)
    {
        if (string.IsNullOrWhiteSpace(document.Markdown))
        {
            return [];
        }

        var markdown = document.Markdown.ReplaceLineEndings("\n");
        var ast = Markdown.Parse(markdown, _pipeline);

        // 1. Geçiş: Bölümleri oluştur
        var sections = SectionBuilder.Build(ast, markdown);

        // 2. Geçiş: Kısa girişleri alt bölümlerle birleştir
        var mergedSections = SectionMerger.Merge(sections, _options.ShortIntroThreshold);

        // 3. Geçiş: Üst sınırı aşan bölümleri blok/tablo sınırlarından böl
        var finalSections = SectionSplitter.Split(mergedSections, _options.MaxChunkSize, _tokenCounter);

        var drafts = new List<ChunkDraft>(finalSections.Count);
        var ordinal = 0;

        foreach (var section in finalSections)
        {
            var cleanedText = MarkdownCleaner.Clean(section.RawMarkdown);
            if (string.IsNullOrWhiteSpace(cleanedText))
            {
                continue;
            }

            var contentType = ContentTypeClassifier.Classify(cleanedText);
            var headingPath = section.HeadingPath.Count > 0 ? string.Join(" > ", section.HeadingPath) : document.Title;
            var sectionAnchor = section.Anchor ?? string.Empty;

            drafts.Add(new ChunkDraft(
                HeadingPath: headingPath,
                SectionAnchor: sectionAnchor,
                Content: cleanedText,
                ContentType: contentType,
                Ordinal: ordinal++));
        }

        return drafts;
    }
}