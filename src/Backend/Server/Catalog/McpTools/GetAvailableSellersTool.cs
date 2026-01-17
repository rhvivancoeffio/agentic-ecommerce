using System.ComponentModel;
using MediatR;
using Application.Sellers.Queries;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Catalog.McpTools;

public sealed class GetAvailableSellersTool
{
    private readonly IMediator _mediator;

    public GetAvailableSellersTool(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Retrieves a list of all available sellers (shops) in the system.
    /// Returns sellers with details including: id, shopKey, name, provider, and isActive status.
    /// Use this tool first to get the shopKey needed for other catalog operations like catalog_list, get_available_categories, and get_available_brands.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "get_available_sellers",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Obteniendo vendedores disponibles...",
        InvokedMessage = "Vendedores obtenidos.")]
    [Description("Retrieves a list of all available sellers (shops) in the system. Use this tool first to get shopKey for other catalog operations.")]
    public async Task<CallToolResult> GetAvailableSellers(
        CancellationToken cancellationToken = default)
    {
        var query = new GetAllSellersQuery();
        var sellers = await _mediator.Send(query, cancellationToken);

        var sellersArray = new JsonArray();
        foreach (var seller in sellers)
        {
            var sellerObj = new JsonObject
            {
                ["id"] = seller.Id.ToString(),
                ["shopKey"] = seller.ShopKey,
                ["name"] = seller.Name,
                ["provider"] = seller.Provider.ToString(),
                ["isActive"] = seller.IsActive
            };
            sellersArray.Add(sellerObj);
        }

        var structuredContent = new JsonObject
        {
            ["sellers"] = sellersArray,
            ["count"] = sellers.Count
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Obteniendo vendedores disponibles...",
            ["openai/toolInvocation/invoked"] = "Vendedores obtenidos."
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Se encontraron {sellers.Count} vendedor(es) disponible(s)"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
