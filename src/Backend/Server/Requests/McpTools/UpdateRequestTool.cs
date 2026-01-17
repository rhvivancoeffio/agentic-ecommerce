using System.ComponentModel;
using MediatR;
using Application.ProductRequests.Commands;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Requests.McpTools;

public sealed class UpdateRequestTool
{
    private readonly IMediator _mediator;

    public UpdateRequestTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Updates a product discount request's suggested price.
    /// Only requests with "Pending" status can be updated.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "update_request",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Actualizando solicitud...",
        InvokedMessage = "Solicitud actualizada.")]
    [Description("Updates the suggested price of a product discount request. Only requests with 'Pending' status can be updated.")]
    public async Task<CallToolResult> UpdateRequest(
        [Description("Request ID (Guid, REQUIRED). The unique identifier of the request to update.")] Guid requestId,
        [Description("Suggested price (decimal, REQUIRED). The new suggested price. Must be greater than 0 and less than the product's current price.")] decimal suggestedPrice,
        CancellationToken cancellationToken = default)
    {
        var command = new UpdateProductRequestCommand(requestId, suggestedPrice);
        await _mediator.Send(command, cancellationToken);

        var structuredContent = new JsonObject
        {
            ["requestId"] = requestId.ToString(),
            ["suggestedPrice"] = suggestedPrice,
            ["updated"] = true
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Actualizando solicitud...",
            ["openai/toolInvocation/invoked"] = "Solicitud actualizada."
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Solicitud {requestId} actualizada exitosamente con precio sugerido: ${suggestedPrice:F2}"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
