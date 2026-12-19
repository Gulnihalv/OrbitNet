using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrbitNet.Core.Indexing;
using OrbitNet.Core.Text;
using OrbitNet.Indexer;
using OrbitNet.Infrastructure.Data;
using OrbitNet.Infrastructure.Indexing.Chunking;
using OrbitNet.Infrastructure.Indexing.Import;
using OrbitNet.Infrastructure.Indexing.EfDocs;
using OrbitNet.Infrastructure.Text;

// --import-chunks: chunks.jsonl'i embedding'siz Postgres'e yazar (parçalama yapılmaz).
const string ImportChunksFlag = "--import-chunks";
var importChunks = args.Contains(ImportChunksFlag);
var builder = Host.CreateApplicationBuilder([.. args.Where(a => a != ImportChunksFlag)]);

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

if (importChunks)
{
    builder.Services.AddOrbitNetDatabase();
    using var importHost = builder.Build();
    return await ChunkImportRunner.RunAsync(importHost, CancellationToken.None);
}

builder.Services.AddSingleton<IndexingPipeline>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
await host.RunAsync();
return Environment.ExitCode;
