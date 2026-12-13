using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrbitNet.Indexer;

public sealed partial class Worker : BackgroundService
{
    private readonly IndexingPipeline _pipeline;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IndexingPipeline pipeline,
        IHostApplicationLifetime lifetime,
        ILogger<Worker> logger)
    {
        _pipeline = pipeline;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var report = await _pipeline.RunAsync(stoppingToken);
            LogCompleted(
                _logger,
                report.TotalDocuments,
                report.TotalChunks,
                report.TokenStats.Median,
                report.TokenStats.P90,
                report.TokenStats.Max);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            LogCancelled(_logger);
        }
        catch (Exception ex)
        {
            LogFailed(_logger, ex);
            Environment.ExitCode = 1;
        }
        finally
        {
            _lifetime.StopApplication();
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Tamamlandı. Doküman: {Docs}, Parça: {Chunks}, Token (Medyan/P90/Maks): {Median}/{P90}/{Max}")]
    private static partial void LogCompleted(
        ILogger logger,
        int docs,
        int chunks,
        double median,
        int p90,
        int max);

    [LoggerMessage(Level = LogLevel.Warning, Message = "İndeksleme iptal edildi.")]
    private static partial void LogCancelled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "İndeksleme hattında beklenmeyen hata oluştu.")]
    private static partial void LogFailed(ILogger logger, Exception ex);
}