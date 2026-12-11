using Markdig;
using OrbitNet.Core.Indexing;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public sealed class DocfxMarkdownChunker : IChunker
{
    private readonly MarkdownPipeline _pipeline;
    private readonly ChunkingOptions _options;

    public DocfxMarkdownChunker(ChunkingOptions options, MarkdownPipeline? pipeline = null)
    {
        _options = options;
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

        var drafts = new List<ChunkDraft>(mergedSections.Count);
        var ordinal = 0;

        foreach (var section in mergedSections)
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