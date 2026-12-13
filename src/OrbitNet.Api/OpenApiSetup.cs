using Microsoft.OpenApi;
using OrbitNet.Api.Contracts;
using OrbitNet.Core.Rag;

namespace OrbitNet.Api;

internal static class OpenApiSetup
{
    /// <summary>SSE olay verileri; web tipleri OpenAPI'den üretildiği için şemaya elle eklenir.</summary>
    private static readonly (string Event, Type Data)[] ChatEvents =
    [
        ("meta", typeof(ChatMetaData)),
        ("citations", typeof(Citation[])),
        ("delta", typeof(ChatDeltaData)),
        ("refusal", typeof(ChatRefusalData)),
        ("done", typeof(ChatDoneData)),
        ("error", typeof(ChatErrorData)),
    ];

    public static IServiceCollection AddOrbitNetOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options => options.AddOperationTransformer(async (operation, context, ct) =>
        {
            if (context.Description.RelativePath != "api/chat" || context.Document is not { } document)
            {
                return;
            }

            var events = new OpenApiSchema { Type = JsonSchemaType.Object, Properties = new Dictionary<string, IOpenApiSchema>() };
            foreach (var (name, type) in ChatEvents)
            {
                var itemType = type.GetElementType() ?? type;
                var schema = await context.GetOrCreateSchemaAsync(itemType, cancellationToken: ct);
                document.AddComponent(itemType.Name, schema);
                IOpenApiSchema reference = new OpenApiSchemaReference(itemType.Name, document);
                events.Properties[name] = type.IsArray
                    ? new OpenApiSchema { Type = JsonSchemaType.Array, Items = reference }
                    : reference;
            }

            document.AddComponent("ChatStreamEvents", events);

            operation.Responses ??= [];
            operation.Responses["200"] = new OpenApiResponse
            {
                Description = "Server-Sent Events. Olay adı → `data` alanının şeması: ChatStreamEvents.",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["text/event-stream"] = new() { Schema = new OpenApiSchemaReference("ChatStreamEvents", document) },
                },
            };
        }));
}
