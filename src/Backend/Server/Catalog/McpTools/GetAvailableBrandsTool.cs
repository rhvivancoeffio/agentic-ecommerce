using System.ComponentModel;
using MediatR;
using Application.Sellers.Queries;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Catalog.McpTools;

public sealed class GetAvailableBrandsTool
{
    private readonly IMediator _mediator;

    public GetAvailableBrandsTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves a list of all available brands for a specific seller (shop).
    /// Returns a list of brand names that can be used as filters in catalog_list.
    /// Use this tool with a shopKey obtained from get_available_sellers to see available brands.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "get_available_brands",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Obteniendo marcas disponibles...",
        InvokedMessage = "Marcas obtenidas.")]
    [Description("Retrieves a list of all available brands for a specific seller. Use shopKey from get_available_sellers to get brands.")]
    public async Task<CallToolResult> GetAvailableBrands(
        [Description("Shop key (string, REQUIRED). Get this value by calling 'get_available_sellers' tool first. Examples: 'mercury', 'coolbox', 'promart', 'plazavea', 'oechsle', 'wong', 'metrope'.")] string shopKey,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAvailableBrandsQuery(shopKey);
        var result = await _mediator.Send(query, cancellationToken);

        var brandsArray = new JsonArray();
        foreach (var brand in result.Brands)
        {
            brandsArray.Add(brand);
        }

        var structuredContent = new JsonObject
        {
            ["brands"] = brandsArray,
            ["count"] = result.Brands.Count,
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
            ["openai/toolInvocation/invoking"] = "Obteniendo marcas disponibles...",
            ["openai/toolInvocation/invoked"] = "Marcas obtenidas."
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Se encontraron {result.Brands.Count} marca(s) disponible(s) para {shopKey}"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
