using Microsoft.Extensions.Options;
using Npgsql;
using OrbitNet.Infrastructure.Rag;
using OrbitNet.Infrastructure.Rag.Remote;

namespace OrbitNet.Api.Endpoints;

public static partial class HealthEndpoints
{
    public const string ConnectionStringName = "Postgres";

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", CheckAsync).WithName("Health");
        return app;
    }

    private static async Task<IResult> CheckAsync(
        IConfiguration configuration,
        IOptions<RagOptions> rag,
        IServiceProvider services,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Results.Problem(
                title: "Postgres bağlantı dizesi tanımlı değil.",
                detail: $"ConnectionStrings:{ConnectionStringName} ayarını user-secrets ile ver (README).",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
        {
            LogPostgresFailed(logger, ex);
            return Results.Problem(
                title: "Postgres'e bağlanılamadı.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (rag.Value.Mode != RagMode.Remote)
        {
            return Results.Ok(new HealthResponse("Healthy", "postgres"));
        }

        // Remote modda Python servisi de sağlıklı olmalı.
        var client = services.GetRequiredService<IRagServiceHealth>();
        return await client.IsHealthyAsync(cancellationToken)
            ? Results.Ok(new HealthResponse("Healthy", "postgres", "python"))
            : Results.Problem(
                title: "Python RAG servisine ulaşılamadı.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Postgres sağlık kontrolü başarısız.")]
    private static partial void LogPostgresFailed(ILogger logger, Exception exception);

    /// <summary><c>Rag</c> yalnızca Remote modda dolu: durumu gösterilen servis.</summary>
    public sealed record HealthResponse(string Status, string Database, string? Rag = null);
}
