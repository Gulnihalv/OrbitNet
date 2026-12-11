using System.Text;
using System.Text.RegularExpressions;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public static partial class SectionBuilder
{
    // Sadece tek başına duran anchor etiketini yakalar (paragraf içi anchor'ları dışlar)
    [GeneratedRegex(@"^\s*<a\s+(?:name|id)\s*=\s*[""']([^""']+)[""']\s*(?:/>|>\s*</a>)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex StandaloneAnchorRegex();

    [GeneratedRegex(@"\[[^\]]+\]\(#tab/[^)]+\)", RegexOptions.IgnoreCase)]
    private static partial Regex TabHeadingRegex();

    public static List<Section> Build(MarkdownDocument document, string markdown)
    {
        var sections = new List<Section>();
        var headingStack = new Stack<(int Level, string Title)>();
        var slugger = new AnchorSlugger();

        IReadOnlyList<string> currentPath = [];
        string? currentAnchor = null;
        var currentLevel = 0;

        var bodyRanges = new List<(int Start, int End)>();
        var rangeStart = -1;
        var rangeEnd = -1;
        string? pendingAnchor = null;

        void CloseCurrentRange()
        {
            if (rangeStart != -1 && rangeEnd >= rangeStart)
            {
                bodyRanges.Add((rangeStart, rangeEnd));
            }

            rangeStart = -1;
            rangeEnd = -1;
        }

        void FlushCurrentSection()
        {
            CloseCurrentRange();

            if (bodyRanges.Count == 0 && currentLevel == 0)
            {
                return;
            }

            var rawMarkdown = bodyRanges.Count == 0
                ? string.Empty
                : string.Join(
                    "\n\n",
                    bodyRanges
                        .Select(r => Slice(markdown, r.Start, r.End).Trim('\n'))
                        .Where(s => !string.IsNullOrWhiteSpace(s)));

            sections.Add(new Section(currentPath, currentAnchor, currentLevel, rawMarkdown));
            bodyRanges.Clear();
        }

        foreach (var block in document)
        {
            // HTML yorum bloklarını (<!-- ... -->) tamamen atla
            if (block is HtmlBlock { Type: HtmlBlockType.Comment })
            {
                CloseCurrentRange();
                continue;
            }

            if (block is HeadingBlock heading)
            {
                var rawHeadingText = ExtractRawHeadingText(heading, markdown);

                // DocFX sekme başlıkları yeni bölüm açmaz, mevcut bölümün gövdesinde kalır.
                if (TabHeadingRegex().IsMatch(rawHeadingText))
                {
                    pendingAnchor = null;
                    ExtendBodySpan(block, ref rangeStart, ref rangeEnd);
                    continue;
                }

                FlushCurrentSection();

                var plainHeadingText = ExtractPlainHeadingText(heading, rawHeadingText);

                while (headingStack.Count > 0 && headingStack.Peek().Level >= heading.Level)
                {
                    headingStack.Pop();
                }

                headingStack.Push((heading.Level, plainHeadingText));

                currentPath = headingStack.Reverse().Select(h => h.Title).ToArray();
                currentLevel = heading.Level;
                currentAnchor = !string.IsNullOrEmpty(pendingAnchor)
                    ? pendingAnchor
                    : slugger.NextAnchor(plainHeadingText);
                pendingAnchor = null;
                continue;
            }

            // Yalnızca tek başına duran <a name="..."> / <a id="..."> bir sonraki başlığa bağlanır
            if (block is HtmlBlock or ParagraphBlock)
            {
                var blockText = Slice(markdown, block.Span.Start, block.Span.End);
                var anchorMatch = StandaloneAnchorRegex().Match(blockText);
                pendingAnchor = anchorMatch.Success
                    ? anchorMatch.Groups[1].Value
                    : null;
            }
            else
            {
                pendingAnchor = null;
            }

            ExtendBodySpan(block, ref rangeStart, ref rangeEnd);
        }

        FlushCurrentSection();
        return sections;
    }

    private static void ExtendBodySpan(Block block, ref int rangeStart, ref int rangeEnd)
    {
        if (block.Span.IsEmpty)
        {
            return;
        }

        if (rangeStart == -1)
        {
            rangeStart = block.Span.Start;
        }

        rangeEnd = Math.Max(rangeEnd, block.Span.End);
    }

    private static string ExtractRawHeadingText(HeadingBlock heading, string markdown)
    {
        var raw = Slice(markdown, heading.Span.Start, heading.Span.End);
        return raw.TrimStart('#').TrimEnd('#').Trim();
    }

    private static string ExtractPlainHeadingText(HeadingBlock heading, string fallbackRaw)
    {
        if (heading.Inline is null)
        {
            return fallbackRaw;
        }

        var sb = new StringBuilder();
        AppendInlineText(heading.Inline, sb);
        var plain = sb.ToString().Trim();
        return string.IsNullOrEmpty(plain) ? fallbackRaw : plain;
    }

    private static void AppendInlineText(ContainerInline container, StringBuilder sb)
    {
        foreach (var inline in container)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    sb.Append(literal.Content.AsSpan());
                    break;
                case CodeInline code:
                    sb.Append(code.Content);
                    break;
                case LineBreakInline:
                    sb.Append(' ');
                    break;
                case ContainerInline nested:
                    AppendInlineText(nested, sb);
                    break;
            }
        }
    }

    private static string Slice(string markdown, int start, int end)
    {
        if (start < 0 || start >= markdown.Length)
        {
            return string.Empty;
        }

        var safeEnd = Math.Min(end, markdown.Length - 1);
        return safeEnd >= start ? markdown[start..(safeEnd + 1)] : string.Empty;
    }
}