using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Indexing;
using OrbitNet.Core.Text;
using OrbitNet.Indexer;
using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Indexing.EfDocs;
using OrbitNet.Infrastructure.Text;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<EfDocsOptions>(
    builder.Configuration.GetSection(EfDocsOptions.SectionName));
builder.Services.Configure<ChunkingOptions>(
    builder.Configuration.GetSection(ChunkingOptions.SectionName));
builder.Services.Configure<IndexingOptions>(
    builder.Configuration.GetSection(IndexingOptions.SectionName));

builder.Services.AddSingleton<ITokenCounter, ApproximateTokenCounter>();
builder.Services.AddSingleton<IDocumentSource>(sp =>
    new EfDocsDocumentSource(
        sp.GetRequiredService<IOptions<EfDocsOptions>>().Value,
        sp.GetRequiredService<ILogger<EfDocsDocumentSource>>()));
builder.Services.AddSingleton<IChunker>(sp =>
    new DocfxMarkdownChunker(
        sp.GetRequiredService<IOptions<ChunkingOptions>>().Value,
        sp.GetRequiredService<ITokenCounter>()));

builder.Services.AddSingleton<IndexingPipeline>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();