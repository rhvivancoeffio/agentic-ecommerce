using System.ComponentModel;
using MediatR;
using Application.Sellers.Queries;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Catalog.McpTools;

public sealed class GetAvailableCategoriesTool
{
    private readonly IMediator _mediator;

    public GetAvailableCategoriesTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves a list of all available categories for a specific seller (shop).
    /// Returns a list of category names that can be used as filters in catalog_list.
    /// Use this tool with a shopKey obtained from get_available_sellers to see available categories.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "get_available_categories",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Obteniendo categorías disponibles...",
        InvokedMessage = "Categorías obtenidas.")]
    [Description("Retrieves a list of all available categories for a specific seller. Use shopKey from get_available_sellers to get categories.")]
    public async Task<CallToolResult> GetAvailableCategories(
        [Description("Shop key (string, REQUIRED). Get this value by calling 'get_available_sellers' tool first. Examples: 'mercury', 'coolbox', 'promart', 'plazavea', 'oechsle', 'wong', 'metrope'.")] string shopKey,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAvailableCategoriesQuery(shopKey);
        var result = await _mediator.Send(query, cancellationToken);

        var categoriesArray = new JsonArray();
        foreach (var category in result.Categories)
        {
            categoriesArray.Add(category);
        }

        var structuredContent = new JsonObject
        {
            ["categories"] = categoriesArray,
            ["count"] = result.Categories.Count,
            ["shopKey"] = shopKey
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Obteniendo categorías disponibles...",
            ["openai/toolInvocation/invoked"] = "Categorías obtenidas."
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Se encontraron {result.Categories.Count} categoría(s) disponible(s) para {shopKey}"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
