using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Dreamweaver.Api.Common;

/// <summary>Title and description shown at the top of the API docs.</summary>
public sealed class DocumentInfoTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Dreamweaver API",
            Version = "v1",
            Description =
                "REST API for Dreamweaver, a world-building platform. Worlds contain articles, and articles are connected by typed "
                + "relationships (World → Article → Relationship).\n\n"
                + "Errors use RFC 9457 problem details (`application/problem+json`). 400 means the request couldn't be read "
                + "(bad JSON, wrong types); 422 means it was read but the values are invalid. Every resource has permission-aware "
                + "`_links`.",
        };
        return Task.CompletedTask;
    }
}
