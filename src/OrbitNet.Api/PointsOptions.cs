namespace OrbitNet.Api;

public sealed class PointsOptions
{
    public const string SectionName = "Points";

    public int TaskWithoutHint { get; set; } = 15;

    public int TaskWithHint { get; set; } = 10;

    public int TaskWithSolution { get; set; }

    public int ChapterCompleted { get; set; } = 50;
}
