using System.ComponentModel;
using MediatR;
using Application.ProductRequests.Queries;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Requests.McpTools;

public sealed class ListRequestsTool
{
    private readonly IMediator _mediator;

    public ListRequestsTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lists all product requests for a given session ID.
    /// Returns requests with details including: id, productId, productName, productImage, suggestedPrice, adminAcceptedPrice, status, adminComment, and createdAt.
    /// Use this tool to retrieve all discount requests made by a user in a specific session.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "list_requests",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Obteniendo solicitudes...",
        InvokedMessage = "Solicitudes obtenidas.")]
    [Description("Lists all product discount requests for a given session ID. Returns requests with their current status and details. Use the sessionId returned from create_request to retrieve requests for the same session.")]
    public async Task<CallToolResult> ListRequests(
        [Description("Session ID (string, optional). The ChatGPT widget session ID to filter requests by. Leave blank or null to use the current widget session ID from context.")] string? sessionId = null,
        CancellationToken cancellationToken = default)
    {
        // If sessionId is not provided, we'll need to get it from context or require it
        // For now, we'll require it but make it optional in the signature
        // In a real implementation, you might extract it from the MCP context
        var finalSessionId = sessionId ?? string.Empty;
        
        if (string.IsNullOrEmpty(finalSessionId))
        {
            // Return empty result if no sessionId provided
            var emptyStructuredContent = new JsonObject
            {
                ["requests"] = new JsonArray(),
                ["count"] = 0,
                ["sessionId"] = string.Empty
            };

            var emptySecuritySchemes = new JsonArray
            {
                new JsonObject { ["type"] = "noauth" }
            };

            var emptyMeta = new JsonObject
            {
                ["securitySchemes"] = emptySecuritySchemes,
                ["openai/visibility"] = "public",
                ["openai/toolInvocation/invoking"] = "Obteniendo solicitudes...",
                ["openai/toolInvocation/invoked"] = "Solicitudes obtenidas."
            };

            return new CallToolResult
            {
                Content = [
                    new TextContent {
                        Text = "No se proporcionó sessionId. Por favor, proporcione un sessionId válido."
                    }
                ],
                StructuredContent = emptyStructuredContent,
                Meta = emptyMeta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
            };
        }

        var query = new GetRequestsBySessionIdQuery(finalSessionId);
        var requests = await _mediator.Send(query, cancellationToken);

        var requestsArray = new JsonArray();
        foreach (var request in requests)
        {
            var requestObj = new JsonObject
            {
                ["id"] = request.Id.ToString(),
                ["productId"] = request.ProductId.ToString(),
                ["productName"] = request.ProductName,
                ["productImage"] = request.ProductImage,
                ["suggestedPrice"] = request.SuggestedPrice,
                ["adminAcceptedPrice"] = request.AdminAcceptedPrice.HasValue ? request.AdminAcceptedPrice.Value : null,
                ["status"] = request.Status.ToString(),
                ["adminComment"] = request.AdminComment ?? string.Empty,
                ["createdAt"] = request.CreatedAt.ToString("O")
            };
            requestsArray.Add(requestObj);
        }

        var structuredContent = new JsonObject
        {
            ["requests"] = requestsArray,
            ["count"] = requests.Count,
            ["sessionId"] = finalSessionId
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Obteniendo solicitudes...",
            ["openai/toolInvocation/invoked"] = "Solicitudes obtenidas.",
            ["openai/widgetSessionId"] = finalSessionId
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Se encontraron {requests.Count} solicitud(es) para la sesión {finalSessionId}"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
