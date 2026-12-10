using System.Text.RegularExpressions;
using Markdig.Syntax;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public static partial class SectionBuilder
{
    [GeneratedRegex(@"<a\s+(?:name|id)\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ExplicitAnchorRegex();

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
        var bodyStart = -1;
        var bodyEnd = -1;
        string? pendingAnchor = null;

        void FlushCurrentSection()
        {
            if (bodyStart == -1 && currentLevel == 0)
            {
                return;
            }

            var rawMarkdown = bodyStart != -1 && bodyEnd >= bodyStart
                ? Slice(markdown, bodyStart, bodyEnd)
                : string.Empty;

            sections.Add(new Section(currentPath, currentAnchor, currentLevel, rawMarkdown));
            bodyStart = -1;
            bodyEnd = -1;
        }

        foreach (var block in document)
        {
            if (block is HeadingBlock heading)
            {
                var headingText = ExtractHeadingText(heading, markdown);

                // DocFX sekme başlıkları yeni bölüm açmaz, mevcut bölümün gövdesinde kalır.
                if (TabHeadingRegex().IsMatch(headingText))
                {
                    ExtendBodySpan(block, ref bodyStart, ref bodyEnd);
                    continue;
                }

                FlushCurrentSection();

                while (headingStack.Count > 0 && headingStack.Peek().Level >= heading.Level)
                {
                    headingStack.Pop();
                }

                headingStack.Push((heading.Level, headingText));

                currentPath = headingStack.Reverse().Select(h => h.Title).ToArray();
                currentLevel = heading.Level;
                currentAnchor = !string.IsNullOrEmpty(pendingAnchor)
                    ? pendingAnchor
                    : slugger.NextAnchor(headingText);
                pendingAnchor = null;
                continue;
            }

            // Açık <a name="..."> / <a id="..."> yakalama
            if (block is HtmlBlock or ParagraphBlock)
            {
                var blockText = Slice(markdown, block.Span.Start, block.Span.End);
                var anchorMatch = ExplicitAnchorRegex().Match(blockText);
                if (anchorMatch.Success)
                {
                    pendingAnchor = anchorMatch.Groups[1].Value;
                }
            }
            else
            {
                pendingAnchor = null;
            }

            ExtendBodySpan(block, ref bodyStart, ref bodyEnd);
        }

        FlushCurrentSection();
        return sections;
    }

    private static void ExtendBodySpan(Block block, ref int bodyStart, ref int bodyEnd)
    {
        if (block.Span.IsEmpty)
        {
            return;
        }

        if (bodyStart == -1)
        {
            bodyStart = block.Span.Start;
        }

        bodyEnd = Math.Max(bodyEnd, block.Span.End);
    }

    private static string ExtractHeadingText(HeadingBlock heading, string markdown)
    {
        var raw = Slice(markdown, heading.Span.Start, heading.Span.End);
        return raw.TrimStart('#').TrimEnd('#').Trim();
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