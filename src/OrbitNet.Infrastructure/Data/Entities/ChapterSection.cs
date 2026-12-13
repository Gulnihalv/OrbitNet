namespace OrbitNet.Infrastructure.Data.Entities;

public sealed class ChapterSection
{
    public int ChapterId { get; set; }
    public required string Url { get; set; }
    public required string SectionAnchor { get; set; }
}
