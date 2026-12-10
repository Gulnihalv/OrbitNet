using Markdig;

namespace OrbitNet.Infrastructure.Indexing.Chunking;

public static class MarkdownPipelineFactory
{
    public static readonly MarkdownPipeline Default = new MarkdownPipelineBuilder().UsePipeTables().Build();

    public static MarkdownPipeline Create() => Default;
}