using System.ComponentModel;
using MediatR;
using Application.ProductRequests.Commands;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Requests.McpTools;

public sealed class DeleteRequestTool
{
    private readonly IMediator _mediator;

    public DeleteRequestTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Deletes a product discount request by its ID.
    /// Permanently removes the request from the system.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "delete_request",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Eliminando solicitud...",
        InvokedMessage = "Solicitud eliminada.")]
    [Description("Deletes a product discount request by its unique identifier. This action cannot be undone.")]
    public async Task<CallToolResult> DeleteRequest(
        [Description("Request ID (Guid, REQUIRED). The unique identifier of the request to delete.")] Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var command = new DeleteProductRequestCommand(requestId);
        await _mediator.Send(command, cancellationToken);

        var structuredContent = new JsonObject
        {
            ["requestId"] = requestId.ToString(),
            ["deleted"] = true
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Eliminando solicitud...",
            ["openai/toolInvocation/invoked"] = "Solicitud eliminada."
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Solicitud {requestId} eliminada exitosamente"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
