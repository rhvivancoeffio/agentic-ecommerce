using System.ComponentModel;
using MediatR;
using Application.ProductRequests.Queries;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Requests.McpTools;

public sealed class OpenMyRequestsTool
{
    private readonly IMediator _mediator;

    public OpenMyRequestsTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Opens a widget view showing all product discount requests for the current session.
    /// Returns requests with details including: id, productId, productName, productImage, suggestedPrice, adminAcceptedPrice, status, adminComment, and createdAt.
    /// Use this tool to display the user's discount requests in a widget interface.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "open_my_requests",
        OutputTemplate = "ui://widget/my-requests.html",
        WidgetAccessible = true,
        ResultCanProduceWidget = true,
        Visibility = "public",
        InvokingMessage = "Abriendo mis solicitudes...",
        InvokedMessage = "Solicitudes abiertas.")]
    [Description("Opens a widget view showing all product discount requests for the current session. Returns requests with their current status and details. Use the sessionId from widget context or provide one explicitly.")]
    public async Task<CallToolResult> OpenMyRequests(
        [Description("Session ID (string, optional). The ChatGPT widget session ID to filter requests by. Leave blank or null to use the current widget session ID from context.")] string? sessionId = null,
        CancellationToken cancellationToken = default)
    {
        // If sessionId is not provided, we'll return empty result
        // The widget will handle getting sessionId from window.openai context
        var finalSessionId = sessionId ?? string.Empty;

        var requestsArray = new JsonArray();
        int requestCount = 0;

        if (!string.IsNullOrEmpty(finalSessionId))
        {
            var query = new GetRequestsBySessionIdQuery(finalSessionId);
            var requests = await _mediator.Send(query, cancellationToken);
            requestCount = requests.Count;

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
        }

        var structuredContent = new JsonObject
        {
            ["requests"] = requestsArray,
            ["count"] = requestCount,
            ["sessionId"] = finalSessionId,
            ["status"] = "completed"
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Abriendo mis solicitudes...",
            ["openai/toolInvocation/invoked"] = "Solicitudes abiertas.",
            ["openai/widgetSessionId"] = finalSessionId
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = requestCount > 0 
                        ? $"Se encontraron {requestCount} solicitud(es) para la sesión {finalSessionId}"
                        : "No se encontraron solicitudes para esta sesión."
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
