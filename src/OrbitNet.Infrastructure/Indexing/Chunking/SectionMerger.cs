namespace OrbitNet.Infrastructure.Indexing.Chunking;

public static class SectionMerger
{
    public static List<Section> Merge(IReadOnlyList<Section> sections, int shortIntroThreshold, Func<Section, bool>? isExcluded = null)
    {
        if (sections.Count <= 1)
        {
            return [.. sections];
        }

        var working = sections.ToList();
        var merged = new List<Section>(working.Count);

        for (var i = 0; i < working.Count; i++)
        {
            var current = working[i];
            var hasNext = i + 1 < working.Count;

            if (hasNext)
            {
                var next = working[i + 1];
                var cleanedCurrent = MarkdownCleaner.Clean(current.RawMarkdown);

                // Dışlanacak bir bölümle birleşen giriş de atılacağından bu durumda birleştirme yapılmaz.
                var wouldBeDropped = isExcluded is not null && isExcluded(next) && !isExcluded(current);

                if (!wouldBeDropped && next.Level > current.Level && cleanedCurrent.Length < shortIntroThreshold)
                {
                    // Mevcut bölüm kısa bir giriş içeriyorsa ve sonraki bölüm daha derin bir seviyedeyse, mevcut bölümün gövdesini sonraki bölümle birleştir.
                    var combinedBody = string.IsNullOrWhiteSpace(current.RawMarkdown)
                        ? next.RawMarkdown
                        : string.IsNullOrWhiteSpace(next.RawMarkdown)
                            ? current.RawMarkdown
                            : $"{current.RawMarkdown.TrimEnd()}\n\n{next.RawMarkdown.TrimStart()}";

                    working[i + 1] = next with { RawMarkdown = combinedBody };
                    continue;
                }
            }

            merged.Add(current);
        }

        return merged;
    }
}